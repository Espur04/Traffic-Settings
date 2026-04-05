using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Game;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using Traffic.CommonData;
using Traffic.Components;
using Traffic.Components.LaneConnections;
using Traffic.Tools;
using Traffic.UISystems;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using NetSubLane = Game.Net.SubLane;
using NetPedestrianLane = Game.Net.PedestrianLane;
using Temp = Game.Tools.Temp;
using TrafficLaneConnection = Traffic.Components.LaneConnections.LaneConnection;

namespace Traffic_Settings
{
    public struct TrafficSettingsBatchEdit : IComponentData { }
    public struct TrafficSettingsDefaultKnown : IComponentData { }
    public struct TrafficSettingsDefaultState : IComponentData
    {
        public int EdgeCount;
        public ulong TopologyHash;
    }

    public struct TrafficSettingsDefaultPending : IComponentData
    {
        public byte FramesRemaining;
        public byte NeedsResetBeforeApply;
    }

    public struct TrafficSettingsNeedsRefresh : IComponentData
    {
        public byte FramesRemaining;
    }

    public partial class TrafficSettingsApplySystem : GameSystemBase
    {
        private const int MinConnectorBatchSize = 1;
        private const int InitialConnectorBatchSize = 4;
        private const int MaxConnectorBatchSize = 16;
        private const int InitialCrosswalkBatchSize = 1;
        private const int MaxCrosswalkBatchSize = 4;
        private const int ResetBatchSize = 128;
        private const int DefaultCandidateResetThreshold = 128;
        private const int DefaultPendingBatchSize = 8;
        private const byte DefaultSettleFrames = 2;
        private const int ConnectorWaitFrames = 20;
        private const int ConnectorPlaybackFrames = 1;
        private const int ApplyPlaybackFrames = 2;
        private const byte CrosswalkRefreshFrames = 6;
        private const int FastConnectorBatchFrames = 1;
        private const int SlowConnectorBatchFrames = 4;
        private const int StableBatchesRequiredForGrowth = 3;
        private const int SlowBatchCooldownFrames = 1;
        private const int TimeoutBatchCooldownFrames = 3;
        private const float SlowProgressWarningSeconds = 8f;
        private const float FastCrosswalkBatchSeconds = 0.003f;
        private const float SlowCrosswalkBatchSeconds = 0.012f;
        private const float SelectableGeometryLengthThreshold = 0.05f;
        private const float SelectableTwoEdgeAbsDotThreshold = 0.85f;

        private static readonly FieldInfo s_FakePrefabRefField = typeof(Traffic.Systems.ModDefaultsSystem)
            .GetField("FakePrefabRef", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        private EntityQuery m_NodeQuery;
        private EntityQuery m_ResetNodeQuery;
        private EntityQuery m_DefaultCandidateQuery;
        private EntityQuery m_DefaultTrackedUpdatedQuery;
        private EntityQuery m_DefaultPendingQuery;
        private EntityQuery m_ExternalEditIntersectionQuery;
        private EntityQuery m_PedestrianLaneQuery;
        private readonly List<Entity> m_PendingNodes = new List<Entity>();
        private readonly List<Entity> m_BatchNodes = new List<Entity>();
        private readonly List<Entity> m_BatchEditEntities = new List<Entity>();
        private readonly List<bool> m_BatchReadyFlags = new List<bool>();
        private readonly List<Entity> m_QueuedExplicitNodes = new List<Entity>();
        private readonly List<Entity> m_SuccessfulExplicitNodes = new List<Entity>();
        private readonly List<Entity> m_DefaultCandidateNodes = new List<Entity>();
        private readonly List<Entity> m_DefaultCrosswalkCandidateNodes = new List<Entity>();
        private readonly List<Entity> m_FallbackUnsafeNodes = new List<Entity>();
        private readonly List<Entity> m_DefaultFallbackUnsafeNodes = new List<Entity>();
        private readonly List<DeferredExplicitAction> m_DeferredExplicitActions = new List<DeferredExplicitAction>();
        private readonly Dictionary<Entity, CrosswalkNodeState> m_CrosswalkNodes = new Dictionary<Entity, CrosswalkNodeState>();

        private GlobalTrafficAction m_ActiveAction;
        private GlobalTrafficAction m_QueuedAction;
        private GlobalTrafficAction m_QueuedFollowUpAction;
        private GlobalTrafficAction m_ActiveFollowUpAction;
        private BulkPhase m_Phase;
        private int m_PendingIndex;
        private int m_TotalNodes;
        private int m_ProcessedNodes;
        private int m_SkippedNodes;
        private int m_PhaseWaitFrames;
        private int m_CurrentConnectorBatchSize = InitialConnectorBatchSize;
        private int m_BatchCooldownFrames;
        private int m_StableBatchCounter;
        private int m_LastConnectorWaitFrames;
        private float m_LastProgressRealtime;
        private bool m_ActionHadWarnings;
        private bool m_LastBatchTimedOut;
        private bool m_QueuedUsesExplicitNodes;
        private bool m_ActiveUsesExplicitNodes;
        private bool m_QueuedShowStatus;
        private bool m_ActiveShowStatus;
        private bool m_DefaultTrackingInitialized;
        private string m_StatusWarningText = string.Empty;
        private GlobalTrafficAction m_QueuedDisplayAction;
        private GlobalTrafficAction m_ActiveDisplayAction;
        private int m_QueuedDisplayTotalNodes;
        private int m_ActiveDisplayTotalNodes;
        private int m_QueuedDisplayProcessedBase;
        private int m_ActiveDisplayProcessedBase;

        private enum BulkPhase
        {
            None,
            WaitingForConnectors,
            WaitingForConnectorPlayback,
            WaitingForApplyPlayback,
        }

        private sealed class CrosswalkNodeState
        {
            public readonly List<Entity> Lanes = new List<Entity>(4);
            public int SafeCrosswalkCount;
            public int UnsafeCrosswalkCount;
            public int EffectiveVisualCrosswalkCount;
            public int CrosswalkCapableEdgeCount;
        }

        private struct DeferredExplicitAction
        {
            public GlobalTrafficAction Action;
            public GlobalTrafficAction FollowUpAction;
            public bool ShowStatus;
            public GlobalTrafficAction DisplayAction;
            public int DisplayTotalNodes;
            public int DisplayProcessedBase;
            public List<Entity> Nodes;
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_NodeQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Node>(),
                    ComponentType.ReadOnly<ConnectedEdge>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });

            m_ResetNodeQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Node>(),
                    ComponentType.ReadOnly<ModifiedLaneConnections>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });

            m_DefaultCandidateQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Node>(),
                    ComponentType.ReadOnly<ConnectedEdge>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<TrafficSettingsDefaultKnown>(),
                },
            });

            m_DefaultTrackedUpdatedQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Node>(),
                    ComponentType.ReadOnly<ConnectedEdge>(),
                    ComponentType.ReadOnly<Updated>(),
                    ComponentType.ReadOnly<TrafficSettingsDefaultKnown>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });

            m_DefaultPendingQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Node>(),
                    ComponentType.ReadOnly<TrafficSettingsDefaultPending>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });

            m_ExternalEditIntersectionQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<EditIntersection>(),
                    ComponentType.ReadOnly<EditLaneConnections>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<TrafficSettingsBatchEdit>(),
                },
            });

            m_PedestrianLaneQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<NetPedestrianLane>(),
                    ComponentType.ReadOnly<Owner>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });
        }

        public bool QueueAction(GlobalTrafficAction action, out string error)
        {
            if (action == GlobalTrafficAction.None)
            {
                error = "Action is None.";
                return false;
            }

            if (m_ActiveAction != GlobalTrafficAction.None || m_QueuedAction != GlobalTrafficAction.None || m_Phase != BulkPhase.None || m_BatchEditEntities.Count > 0)
            {
                TrafficSettingsStatusState.ShowBusy(BuildBusyStatusText());
                error = $"Another bulk action is already running. {DescribeBusyState()}";
                return false;
            }

            if (!m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Warning, "Traffic is already editing an intersection. Close it before starting a global action.");
                error = "Traffic lane connector tool is already editing an intersection. Close it before running a global action.";
                return false;
            }

            m_QueuedExplicitNodes.Clear();
            m_QueuedUsesExplicitNodes = false;
            m_QueuedShowStatus = true;
            m_QueuedFollowUpAction = GlobalTrafficAction.None;
            m_QueuedAction = action;
            m_QueuedDisplayAction = action;
            m_QueuedDisplayTotalNodes = 0;
            m_QueuedDisplayProcessedBase = 0;
            TrafficSettingsStatusState.ShowBusy(BuildBusyStatusText());
            error = null;
            return true;
        }

        private bool QueueExplicitAction(GlobalTrafficAction action, List<Entity> nodes, GlobalTrafficAction followUpAction, bool showStatus, out string error, GlobalTrafficAction displayAction = GlobalTrafficAction.None, int displayTotalNodes = 0, int displayProcessedBase = 0)
        {
            if (action == GlobalTrafficAction.None)
            {
                error = "Action is None.";
                return false;
            }

            if (nodes == null || nodes.Count == 0)
            {
                error = "No target intersections were provided.";
                return false;
            }

            if (m_ActiveAction != GlobalTrafficAction.None || m_QueuedAction != GlobalTrafficAction.None || m_Phase != BulkPhase.None || m_BatchEditEntities.Count > 0 || m_DeferredExplicitActions.Count > 0)
            {
                if (showStatus || m_ActiveShowStatus || m_QueuedShowStatus)
                {
                    TrafficSettingsStatusState.ShowBusy(BuildBusyStatusText());
                }
                error = $"Another bulk action is already running. {DescribeBusyState()}";
                return false;
            }

            if (!m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                if (showStatus)
                {
                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Warning, "Traffic is already editing an intersection. Close it before starting a global action.");
                }
                error = "Traffic lane connector tool is already editing an intersection. Close it before running a global action.";
                return false;
            }

            m_QueuedExplicitNodes.Clear();
            for (int i = 0; i < nodes.Count; i++)
            {
                Entity node = nodes[i];
                if (node != Entity.Null)
                {
                    m_QueuedExplicitNodes.Add(node);
                }
            }

            if (m_QueuedExplicitNodes.Count == 0)
            {
                error = "No valid target intersections were provided.";
                return false;
            }

            m_QueuedUsesExplicitNodes = true;
            m_QueuedShowStatus = showStatus;
            m_QueuedFollowUpAction = followUpAction;
            m_QueuedAction = action;
            m_QueuedDisplayAction = displayAction == GlobalTrafficAction.None ? action : displayAction;
            m_QueuedDisplayTotalNodes = displayTotalNodes;
            m_QueuedDisplayProcessedBase = displayProcessedBase;
            if (showStatus)
            {
                TrafficSettingsStatusState.ShowBusy(BuildBusyStatusText());
            }
            error = null;
            return true;
        }

        public bool IsBusy => m_ActiveAction != GlobalTrafficAction.None ||
                              m_QueuedAction != GlobalTrafficAction.None ||
                              m_Phase != BulkPhase.None ||
                              m_BatchEditEntities.Count > 0 ||
                              m_DeferredExplicitActions.Count > 0;

        public string GetBusyStatusText()
        {
            return BuildBusyStatusText();
        }

        private void EnqueueDeferredExplicitAction(GlobalTrafficAction action, List<Entity> nodes, GlobalTrafficAction followUpAction = GlobalTrafficAction.None, bool showStatus = false, GlobalTrafficAction displayAction = GlobalTrafficAction.None, int displayTotalNodes = 0, int displayProcessedBase = 0)
        {
            if (action == GlobalTrafficAction.None || nodes == null || nodes.Count == 0)
            {
                return;
            }

            List<Entity> copy = new List<Entity>(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                Entity node = nodes[i];
                if (node != Entity.Null)
                {
                    copy.Add(node);
                }
            }

            if (copy.Count == 0)
            {
                return;
            }

            m_DeferredExplicitActions.Add(new DeferredExplicitAction
            {
                Action = action,
                FollowUpAction = followUpAction,
                ShowStatus = showStatus,
                DisplayAction = displayAction == GlobalTrafficAction.None ? action : displayAction,
                DisplayTotalNodes = displayTotalNodes,
                DisplayProcessedBase = displayProcessedBase,
                Nodes = copy,
            });
        }

        private void TryQueueDeferredAction()
        {
            if (m_DeferredExplicitActions.Count == 0 ||
                m_ActiveAction != GlobalTrafficAction.None ||
                m_QueuedAction != GlobalTrafficAction.None ||
                m_Phase != BulkPhase.None ||
                m_BatchEditEntities.Count > 0 ||
                !m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            while (m_DeferredExplicitActions.Count > 0)
            {
                DeferredExplicitAction deferred = m_DeferredExplicitActions[0];
                m_DeferredExplicitActions.RemoveAt(0);
                if (deferred.Nodes == null || deferred.Nodes.Count == 0)
                {
                    continue;
                }

                if (QueueExplicitAction(deferred.Action, deferred.Nodes, deferred.FollowUpAction, deferred.ShowStatus, out string error, deferred.DisplayAction, deferred.DisplayTotalNodes, deferred.DisplayProcessedBase))
                {
                    return;
                }

                Mod.LogError($"Failed to queue deferred action {deferred.Action}: {error}");
            }
        }

        protected override void OnUpdate()
        {
            if (m_NodeQuery.IsEmptyIgnoreFilter)
            {
                m_DefaultTrackingInitialized = false;
            }

            if (m_ActiveAction == GlobalTrafficAction.None && m_QueuedAction == GlobalTrafficAction.None)
            {
                TryQueueDeferredAction();
            }

            if (m_ActiveAction == GlobalTrafficAction.None)
            {
                TryBeginQueuedAction();
            }

            if (m_ActiveAction == GlobalTrafficAction.None)
            {
                TryQueueDefaultAction();
                TryBeginQueuedAction();
            }

            if (m_ActiveAction == GlobalTrafficAction.None)
            {
                return;
            }

            if (IsCrosswalkAction(m_ActiveAction))
            {
                UpdateCrosswalkBatch();
                UpdateBusyStatus();
                return;
            }

            if (m_ActiveAction == GlobalTrafficAction.ResetToVanilla)
            {
                UpdateResetBatch();
                UpdateBusyStatus();
                return;
            }

            if (m_Phase == BulkPhase.None && m_BatchCooldownFrames > 0)
            {
                m_BatchCooldownFrames--;
                UpdateBusyStatus();
                return;
            }

            switch (m_Phase)
            {
                case BulkPhase.None:
                    if (!StartNextConnectorBatch())
                    {
                        FinishActiveAction();
                    }
                    break;
                case BulkPhase.WaitingForConnectors:
                    UpdateWaitingForConnectors();
                    break;
                case BulkPhase.WaitingForConnectorPlayback:
                    UpdateWaitingForConnectorPlayback();
                    break;
                case BulkPhase.WaitingForApplyPlayback:
                    UpdateWaitingForApplyPlayback();
                    break;
            }

            UpdateBusyStatus();
        }

        private void TryBeginQueuedAction()
        {
            if (m_QueuedAction == GlobalTrafficAction.None)
            {
                return;
            }

            if (!m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                if (m_QueuedShowStatus)
                {
                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Warning, "Traffic is already editing an intersection. Close it before starting a global action.");
                }
                Mod.LogError("Traffic lane connector tool is already editing an intersection. Global action cancelled.");
                m_QueuedAction = GlobalTrafficAction.None;
                m_QueuedShowStatus = false;
                return;
            }

            if (!IsCrosswalkAction(m_QueuedAction) && m_QueuedAction != GlobalTrafficAction.ResetToVanilla && !TryGetFakePrefabRef(out _))
            {
                if (m_QueuedShowStatus)
                {
                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, "Traffic lane-connection data is not ready yet. Load a save first.");
                }
                Mod.LogError("Traffic lane-connection data is not ready yet. Load a save first.");
                m_QueuedAction = GlobalTrafficAction.None;
                m_QueuedShowStatus = false;
                return;
            }

            m_PendingNodes.Clear();
            m_FallbackUnsafeNodes.Clear();
            m_PendingIndex = 0;
            m_TotalNodes = 0;
            m_ProcessedNodes = 0;
            m_SkippedNodes = 0;
            m_BatchCooldownFrames = 0;
            ClearBatchState();
            m_SuccessfulExplicitNodes.Clear();
            m_CrosswalkNodes.Clear();

            m_ActiveAction = m_QueuedAction;
            m_ActiveFollowUpAction = m_QueuedFollowUpAction;
            m_ActiveUsesExplicitNodes = m_QueuedUsesExplicitNodes;
            m_ActiveShowStatus = m_QueuedShowStatus;
            m_ActiveDisplayAction = m_QueuedDisplayAction == GlobalTrafficAction.None ? m_QueuedAction : m_QueuedDisplayAction;
            m_ActiveDisplayTotalNodes = m_QueuedDisplayTotalNodes;
            m_ActiveDisplayProcessedBase = m_QueuedDisplayProcessedBase;
            m_QueuedAction = GlobalTrafficAction.None;
            m_QueuedFollowUpAction = GlobalTrafficAction.None;
            m_QueuedUsesExplicitNodes = false;
            m_QueuedShowStatus = false;
            m_QueuedDisplayAction = GlobalTrafficAction.None;
            m_QueuedDisplayTotalNodes = 0;
            m_QueuedDisplayProcessedBase = 0;

            bool splitCombinedCrosswalkRemoval = m_ActiveAction == GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe;
            if (splitCombinedCrosswalkRemoval)
            {
                m_ActiveDisplayAction = GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe;
                m_ActiveAction = GlobalTrafficAction.RemoveAllCrosswalkVisuals;
            }

            if (IsCrosswalkAction(m_ActiveAction))
            {
                m_CurrentConnectorBatchSize = InitialCrosswalkBatchSize;
                m_StableBatchCounter = 0;
                BuildCrosswalkNodeSnapshot();
            }

            if (splitCombinedCrosswalkRemoval)
            {
                PrepareCombinedCrosswalkRemovalTargets();
            }
            else if (m_ActiveUsesExplicitNodes)
            {
                for (int i = 0; i < m_QueuedExplicitNodes.Count; i++)
                {
                    Entity node = m_QueuedExplicitNodes[i];
                    if (!EntityManager.Exists(node))
                    {
                        continue;
                    }

                    bool include = ShouldIncludeNodeForAction(node, m_ActiveAction);
                    if (!include)
                    {
                        continue;
                    }

                    m_PendingNodes.Add(node);
                }
            }
            else if (m_ActiveAction == GlobalTrafficAction.ResetToVanilla)
            {
                CollectResetNodes(m_PendingNodes);
            }
            else
            {
                CollectNodesForAction(m_ActiveAction, m_PendingNodes, m_FallbackUnsafeNodes);
                if (m_ActiveAction == GlobalTrafficAction.RemoveUTurns && m_FallbackUnsafeNodes.Count > 0)
                {
                    int combinedTotalNodes = m_PendingNodes.Count + m_FallbackUnsafeNodes.Count;
                    m_ActiveDisplayAction = GlobalTrafficAction.RemoveUTurns;
                    m_ActiveDisplayTotalNodes = combinedTotalNodes;
                    EnqueueDeferredExplicitAction(
                        GlobalTrafficAction.RemoveUnsafe,
                        m_FallbackUnsafeNodes,
                        GlobalTrafficAction.None,
                        m_ActiveShowStatus,
                        GlobalTrafficAction.RemoveUTurns,
                        combinedTotalNodes,
                        m_PendingNodes.Count);
                }
            }

            m_QueuedExplicitNodes.Clear();

            if (m_PendingNodes.Count == 0)
            {
                if (m_DeferredExplicitActions.Count == 0)
                {
                    if (m_ActiveShowStatus)
                    {
                        TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Warning, $"No eligible intersections were found for {GetActionLabel(m_ActiveAction)}.");
                    }
                    Mod.LogInfo($"No eligible intersections found for action {m_ActiveAction}.");
                }
                FinishActiveAction();
                return;
            }

            m_TotalNodes = m_PendingNodes.Count;
            if (m_ActiveDisplayTotalNodes <= 0)
            {
                m_ActiveDisplayTotalNodes = m_TotalNodes;
            }
            if (m_ActiveShowStatus)
            {
                BeginActionStatusTracking();
                UpdateBusyStatus();
            }
            Mod.LogInfo($"Queued action {m_ActiveAction} for {m_PendingNodes.Count} intersections. BatchSize={GetCurrentConnectorBatchSize()}.");
        }

        private void PrepareCombinedCrosswalkRemovalTargets()
        {
            m_FallbackUnsafeNodes.Clear();
            HashSet<Entity> visualNodes = new HashSet<Entity>();
            HashSet<Entity> unsafeNodes = new HashSet<Entity>();

            void AddExplicitNode(Entity node)
            {
                if (!EntityManager.Exists(node))
                {
                    return;
                }

                if (ShouldIncludeNodeForAction(node, GlobalTrafficAction.RemoveAllCrosswalkVisuals) &&
                    visualNodes.Add(node))
                {
                    m_PendingNodes.Add(node);
                }

                if (ShouldIncludeNodeForAction(node, GlobalTrafficAction.RemoveAllUnsafeCrosswalks) &&
                    unsafeNodes.Add(node))
                {
                    m_FallbackUnsafeNodes.Add(node);
                }
            }

            if (m_ActiveUsesExplicitNodes)
            {
                for (int i = 0; i < m_QueuedExplicitNodes.Count; i++)
                {
                    AddExplicitNode(m_QueuedExplicitNodes[i]);
                }
            }
            else
            {
                foreach (KeyValuePair<Entity, CrosswalkNodeState> entry in m_CrosswalkNodes)
                {
                    Entity node = entry.Key;
                    if (!EntityManager.Exists(node))
                    {
                        continue;
                    }

                    if (ShouldIncludeCrosswalkNodeForAction(entry.Value, GlobalTrafficAction.RemoveAllCrosswalkVisuals) &&
                        visualNodes.Add(node))
                    {
                        m_PendingNodes.Add(node);
                    }

                    if (ShouldIncludeCrosswalkNodeForAction(entry.Value, GlobalTrafficAction.RemoveAllUnsafeCrosswalks) &&
                        unsafeNodes.Add(node))
                    {
                        m_FallbackUnsafeNodes.Add(node);
                    }
                }
            }

            if (m_FallbackUnsafeNodes.Count == 0)
            {
                return;
            }

            int totalSteps = m_PendingNodes.Count + m_FallbackUnsafeNodes.Count;
            if (m_ActiveDisplayTotalNodes <= 0)
            {
                m_ActiveDisplayTotalNodes = totalSteps;
            }

            EnqueueDeferredExplicitAction(
                GlobalTrafficAction.RemoveAllUnsafeCrosswalks,
                m_FallbackUnsafeNodes,
                GlobalTrafficAction.None,
                m_ActiveShowStatus,
                GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe,
                totalSteps,
                m_PendingNodes.Count);
        }

        private void CollectNodesForAction(GlobalTrafficAction action, List<Entity> result, List<Entity> fallbackUnsafeResult)
        {
            if (IsCrosswalkAction(action))
            {
                foreach (KeyValuePair<Entity, CrosswalkNodeState> entry in m_CrosswalkNodes)
                {
                    if (!EntityManager.Exists(entry.Key) || !ShouldIncludeCrosswalkNodeForAction(entry.Value, action))
                    {
                        continue;
                    }

                    result.Add(entry.Key);
                }

                return;
            }

            using NativeArray<Entity> nodes = m_NodeQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < nodes.Length; i++)
            {
                Entity node = nodes[i];
                if (ShouldIncludeNodeForAction(node, action))
                {
                    result.Add(node);
                }
                else if (action == GlobalTrafficAction.RemoveUTurns && IsUnsafeFallbackNode(node))
                {
                    fallbackUnsafeResult?.Add(node);
                }
            }
        }

        private void CollectResetNodes(List<Entity> result)
        {
            using NativeArray<Entity> nodes = m_ResetNodeQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < nodes.Length; i++)
            {
                Entity node = nodes[i];
                if (EntityManager.Exists(node))
                {
                    result.Add(node);
                }
            }
        }

        private void TryQueueDefaultAction()
        {
            if (m_ActiveAction != GlobalTrafficAction.None || m_QueuedAction != GlobalTrafficAction.None || m_Phase != BulkPhase.None || m_BatchEditEntities.Count > 0)
            {
                return;
            }

            if (!m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            if (m_NodeQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            if (!m_DefaultTrackingInitialized)
            {
                InitializeDefaultKnownNodes();
                m_DefaultTrackingInitialized = true;
                return;
            }

            Mod.GetNewIntersectionDefaultActions(out GlobalTrafficAction primaryAction, out GlobalTrafficAction followUpAction);
            Mod.GetNewIntersectionCrosswalkDefaultAction(out GlobalTrafficAction crosswalkAction);

            if (primaryAction != GlobalTrafficAction.None && !TryGetFakePrefabRef(out _))
            {
                return;
            }

            m_DefaultCandidateNodes.Clear();
            m_DefaultCrosswalkCandidateNodes.Clear();
            m_DefaultFallbackUnsafeNodes.Clear();
            int changedTrackedNodes = TrackChangedTrackedNodes(primaryAction != GlobalTrafficAction.None || crosswalkAction != GlobalTrafficAction.None);
            if (changedTrackedNodes > 0)
            {
                Mod.LogInfo($"Default tracking detected {changedTrackedNodes} changed intersections.");
            }

            if (!m_DefaultCandidateQuery.IsEmptyIgnoreFilter)
            {
                using NativeArray<Entity> candidates = m_DefaultCandidateQuery.ToEntityArray(Allocator.Temp);
                if (candidates.Length >= DefaultCandidateResetThreshold)
                {
                    int initialized = MarkKnownNodes(candidates);
                    if (initialized > 0)
                    {
                        Mod.LogInfo($"Initialized tracking for {initialized} new nodes.");
                    }
                }
                else
                {
                    for (int i = 0; i < candidates.Length; i++)
                    {
                        Entity node = candidates[i];
                        if (!UpsertNodeTracking(node))
                        {
                            continue;
                        }

                        if (primaryAction != GlobalTrafficAction.None || crosswalkAction != GlobalTrafficAction.None)
                        {
                            SchedulePendingDefaultEvaluation(node);
                        }
                    }
                }
            }

            if (crosswalkAction != GlobalTrafficAction.None)
            {
                BuildCrosswalkNodeSnapshot();
            }

            CollectReadyPendingDefaultNodes(primaryAction, crosswalkAction);

            if (m_DefaultCandidateNodes.Count == 0 &&
                m_DefaultCrosswalkCandidateNodes.Count == 0 &&
                m_DefaultFallbackUnsafeNodes.Count == 0)
            {
                return;
            }

            if (primaryAction == GlobalTrafficAction.RemoveUnsafe)
            {
                List<Entity> unsafeNodes = new List<Entity>(m_DefaultCandidateNodes.Count + m_DefaultFallbackUnsafeNodes.Count);
                unsafeNodes.AddRange(m_DefaultCandidateNodes);
                unsafeNodes.AddRange(m_DefaultFallbackUnsafeNodes);

                if (!QueueExplicitAction(GlobalTrafficAction.RemoveUnsafe, unsafeNodes, GlobalTrafficAction.None, false, out string error))
                {
                    Mod.LogError($"Failed to queue default action for new or modified intersections: {error}");
                    return;
                }

                Mod.LogInfo($"Queued default action {GlobalTrafficAction.RemoveUnsafe} for {unsafeNodes.Count} new or modified intersections.");
                return;
            }

            if (m_DefaultCandidateNodes.Count > 0)
            {
                if (!QueueExplicitAction(primaryAction, m_DefaultCandidateNodes, followUpAction, false, out string error))
                {
                    Mod.LogError($"Failed to queue default action for new or modified intersections: {error}");
                    return;
                }

                Mod.LogInfo($"Queued default action {primaryAction} for {m_DefaultCandidateNodes.Count} new or modified intersections.");
            }

            if (m_DefaultCrosswalkCandidateNodes.Count > 0)
            {
                if (m_DefaultCandidateNodes.Count == 0 && m_DefaultFallbackUnsafeNodes.Count == 0)
                {
                    if (!QueueExplicitAction(crosswalkAction, m_DefaultCrosswalkCandidateNodes, GlobalTrafficAction.None, false, out string error))
                    {
                        Mod.LogError($"Failed to queue default crosswalk action: {error}");
                        return;
                    }

                    Mod.LogInfo($"Queued default crosswalk action {crosswalkAction} for {m_DefaultCrosswalkCandidateNodes.Count} new or modified intersections.");
                }
                else
                {
                    EnqueueDeferredExplicitAction(crosswalkAction, m_DefaultCrosswalkCandidateNodes);
                }
            }

            if (m_DefaultFallbackUnsafeNodes.Count > 0)
            {
                if (m_DefaultCandidateNodes.Count == 0)
                {
                    if (!QueueExplicitAction(GlobalTrafficAction.RemoveUnsafe, m_DefaultFallbackUnsafeNodes, GlobalTrafficAction.None, false, out string error))
                    {
                        Mod.LogError($"Failed to queue default unsafe fallback action: {error}");
                        return;
                    }

                    Mod.LogInfo($"Queued default unsafe fallback for {m_DefaultFallbackUnsafeNodes.Count} inmodifiable intersections.");
                }
                else
                {
                    EnqueueDeferredExplicitAction(GlobalTrafficAction.RemoveUnsafe, m_DefaultFallbackUnsafeNodes);
                }
            }
        }

        private void InitializeDefaultKnownNodes()
        {
            using NativeArray<Entity> nodes = m_NodeQuery.ToEntityArray(Allocator.Temp);
            int knownCount = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!UpsertNodeTracking(nodes[i]))
                {
                    continue;
                }

                knownCount++;
            }

            if (knownCount > 0)
            {
                Mod.LogInfo($"Initialized default tracking for {knownCount} existing nodes.");
            }
        }

        private int MarkKnownNodes(NativeArray<Entity> nodes)
        {
            int count = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!UpsertNodeTracking(nodes[i]))
                {
                    continue;
                }

                count++;
            }

            return count;
        }

        private int TrackChangedTrackedNodes(bool shouldScheduleDefaultApply)
        {
            if (m_DefaultTrackedUpdatedQuery.IsEmptyIgnoreFilter)
            {
                return 0;
            }

            int changedCount = 0;
            using NativeArray<Entity> nodes = m_DefaultTrackedUpdatedQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < nodes.Length; i++)
            {
                Entity node = nodes[i];
                if (!TryBuildDefaultTrackingState(node, out TrafficSettingsDefaultState currentState))
                {
                    continue;
                }

                if (!EntityManager.HasComponent<TrafficSettingsDefaultState>(node))
                {
                    EntityManager.AddComponentData(node, currentState);
                    continue;
                }

                TrafficSettingsDefaultState previousState = EntityManager.GetComponentData<TrafficSettingsDefaultState>(node);
                if (!HasTopologyChanged(previousState, currentState))
                {
                    continue;
                }

                EntityManager.SetComponentData(node, currentState);
                changedCount++;

                if (HasCustomLaneOverrides(node) || shouldScheduleDefaultApply)
                {
                    SchedulePendingDefaultEvaluation(node);
                }
                else
                {
                    ClearPendingDefaultEvaluation(node);
                }
            }

            return changedCount;
        }

        private bool UpsertNodeTracking(Entity node)
        {
            if (!TryBuildDefaultTrackingState(node, out TrafficSettingsDefaultState state))
            {
                return false;
            }

            bool changed = false;
            if (!EntityManager.HasComponent<TrafficSettingsDefaultKnown>(node))
            {
                EntityManager.AddComponent<TrafficSettingsDefaultKnown>(node);
                changed = true;
            }

            if (EntityManager.HasComponent<TrafficSettingsDefaultState>(node))
            {
                EntityManager.SetComponentData(node, state);
            }
            else
            {
                EntityManager.AddComponentData(node, state);
                changed = true;
            }

            return changed;
        }

        private bool TryBuildDefaultTrackingState(Entity node, out TrafficSettingsDefaultState state)
        {
            state = default;
            if (!EntityManager.Exists(node) ||
                EntityManager.HasComponent<Deleted>(node) ||
                EntityManager.HasComponent<Temp>(node) ||
                !EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                return false;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
            List<ulong> topologyEntries = new List<ulong>(connectedEdges.Length);
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (edgeEntity == Entity.Null)
                {
                    continue;
                }

                ulong entry = GetTopologyEntryKey(edgeEntity);
                if (EntityManager.Exists(edgeEntity) && EntityManager.HasComponent<Composition>(edgeEntity))
                {
                    entry ^= GetTopologyEntryKey(EntityManager.GetComponentData<Composition>(edgeEntity).m_Edge);
                }

                topologyEntries.Add(entry);
            }

            topologyEntries.Sort();

            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < topologyEntries.Count; i++)
            {
                hash ^= topologyEntries[i];
                hash *= 1099511628211UL;
            }

            state = new TrafficSettingsDefaultState
            {
                EdgeCount = connectedEdges.Length,
                TopologyHash = hash,
            };

            return true;
        }

        private static bool HasTopologyChanged(TrafficSettingsDefaultState previous, TrafficSettingsDefaultState current)
        {
            return previous.EdgeCount != current.EdgeCount || previous.TopologyHash != current.TopologyHash;
        }

        private static ulong GetTopologyEntryKey(Entity entity)
        {
            return ((ulong)(uint)entity.Index << 32) | (uint)entity.Version;
        }

        private bool HasCustomLaneOverrides(Entity node)
        {
            return EntityManager.Exists(node) &&
                   (EntityManager.HasBuffer<ModifiedLaneConnections>(node) || EntityManager.HasComponent<ModifiedConnections>(node));
        }

        private void SchedulePendingDefaultEvaluation(Entity node)
        {
            if (node == Entity.Null || !EntityManager.Exists(node))
            {
                return;
            }

            TrafficSettingsDefaultPending pending = EntityManager.HasComponent<TrafficSettingsDefaultPending>(node)
                ? EntityManager.GetComponentData<TrafficSettingsDefaultPending>(node)
                : default;

            pending.FramesRemaining = DefaultSettleFrames;
            if (HasCustomLaneOverrides(node))
            {
                pending.NeedsResetBeforeApply = 1;
            }

            if (EntityManager.HasComponent<TrafficSettingsDefaultPending>(node))
            {
                EntityManager.SetComponentData(node, pending);
            }
            else
            {
                EntityManager.AddComponentData(node, pending);
            }
        }

        private void ClearPendingDefaultEvaluation(Entity node)
        {
            if (node != Entity.Null && EntityManager.Exists(node) && EntityManager.HasComponent<TrafficSettingsDefaultPending>(node))
            {
                EntityManager.RemoveComponent<TrafficSettingsDefaultPending>(node);
            }
        }

        private void CollectReadyPendingDefaultNodes(GlobalTrafficAction primaryAction, GlobalTrafficAction crosswalkAction)
        {
            if (m_DefaultPendingQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            using NativeArray<Entity> nodes = m_DefaultPendingQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < nodes.Length; i++)
            {
                Entity node = nodes[i];
                if (!EntityManager.Exists(node))
                {
                    continue;
                }

                TrafficSettingsDefaultPending pending = EntityManager.GetComponentData<TrafficSettingsDefaultPending>(node);
                if (EntityManager.HasComponent<Updated>(node))
                {
                    pending.FramesRemaining = DefaultSettleFrames;
                    EntityManager.SetComponentData(node, pending);
                    continue;
                }

                if (pending.FramesRemaining > 0)
                {
                    pending.FramesRemaining--;
                    EntityManager.SetComponentData(node, pending);
                    continue;
                }

                if (pending.NeedsResetBeforeApply != 0)
                {
                    if (HasCustomLaneOverrides(node))
                    {
                        ResetNodeToVanilla(node);
                    }

                    pending.NeedsResetBeforeApply = 0;
                    pending.FramesRemaining = DefaultSettleFrames;
                    EntityManager.SetComponentData(node, pending);
                    continue;
                }

                if (primaryAction == GlobalTrafficAction.None && crosswalkAction == GlobalTrafficAction.None)
                {
                    ClearPendingDefaultEvaluation(node);
                    continue;
                }

                if (ShouldIncludeNodeForAction(node, primaryAction))
                {
                    m_DefaultCandidateNodes.Add(node);
                }
                else if (ShouldUseUnsafeFallbackForAction(primaryAction) && IsUnsafeFallbackNode(node))
                {
                    m_DefaultFallbackUnsafeNodes.Add(node);
                }

                if (crosswalkAction != GlobalTrafficAction.None && ShouldIncludeNodeForAction(node, crosswalkAction))
                {
                    m_DefaultCrosswalkCandidateNodes.Add(node);
                }

                ClearPendingDefaultEvaluation(node);
                if (m_DefaultCandidateNodes.Count +
                    m_DefaultCrosswalkCandidateNodes.Count +
                    m_DefaultFallbackUnsafeNodes.Count >= DefaultPendingBatchSize)
                {
                    break;
                }
            }
        }

        private void UpdateResetBatch()
        {
            int handled = 0;
            while (m_PendingIndex < m_PendingNodes.Count && handled < ResetBatchSize)
            {
                Entity node = m_PendingNodes[m_PendingIndex++];
                handled++;

                if (!EntityManager.Exists(node) || !EntityManager.HasBuffer<ModifiedLaneConnections>(node))
                {
                    m_SkippedNodes++;
                    ReportProgressIfNeeded();
                    continue;
                }

                ResetNodeToVanilla(node);
                m_ProcessedNodes++;
                ReportProgressIfNeeded();
            }

            if (m_PendingIndex >= m_PendingNodes.Count)
            {
                FinishActiveAction();
            }
        }

        private void UpdateCrosswalkBatch()
        {
            if (m_BatchCooldownFrames > 0)
            {
                m_BatchCooldownFrames--;
                return;
            }

            int batchSize = GetCurrentConnectorBatchSize();
            int handled = 0;
            float batchStart = UnityEngine.Time.realtimeSinceStartup;
            m_BatchNodes.Clear();

            while (m_PendingIndex < m_PendingNodes.Count && handled < batchSize)
            {
                Entity node = m_PendingNodes[m_PendingIndex++];
                handled++;
                m_BatchNodes.Add(node);

                if (!EntityManager.Exists(node) || !m_CrosswalkNodes.TryGetValue(node, out CrosswalkNodeState nodeState))
                {
                    m_SkippedNodes++;
                    ReportProgressIfNeeded();
                    continue;
                }

                if (ApplyCrosswalkActionToNode(node, nodeState, m_ActiveAction))
                {
                    m_ProcessedNodes++;
                }
                else
                {
                    m_ProcessedNodes++;
                }

                ReportProgressIfNeeded();
            }

            if (handled > 0)
            {
                AdaptCrosswalkBatchAfterBatch(UnityEngine.Time.realtimeSinceStartup - batchStart, handled);
            }

            if (m_PendingIndex >= m_PendingNodes.Count)
            {
                FinishActiveAction();
            }
        }

        private bool StartNextConnectorBatch()
        {
            ClearBatchState();
            int batchSize = GetCurrentConnectorBatchSize();
            m_LastConnectorWaitFrames = 0;
            m_LastBatchTimedOut = false;

            while (m_PendingIndex < m_PendingNodes.Count && m_BatchNodes.Count < batchSize)
            {
                Entity node = m_PendingNodes[m_PendingIndex++];
                if (!ShouldIncludeNodeForAction(node, m_ActiveAction))
                {
                    m_SkippedNodes++;
                    ReportProgressIfNeeded();
                    continue;
                }

                Entity editEntity = EntityManager.CreateEntity();
                EntityManager.AddComponent<TrafficSettingsBatchEdit>(editEntity);
                EntityManager.AddComponentData(editEntity, new EditIntersection { node = node });
                EntityManager.AddComponent<EditLaneConnections>(editEntity);
                EntityManager.AddComponent<Updated>(editEntity);

                m_BatchNodes.Add(node);
                m_BatchEditEntities.Add(editEntity);
                m_BatchReadyFlags.Add(false);
            }

            if (m_BatchNodes.Count == 0)
            {
                return false;
            }

            m_Phase = BulkPhase.WaitingForConnectors;
            m_PhaseWaitFrames = 0;
            return true;
        }

        private void UpdateWaitingForConnectors()
        {
            int readyCount = 0;
            for (int i = 0; i < m_BatchEditEntities.Count; i++)
            {
                Entity editEntity = m_BatchEditEntities[i];
                bool ready = EntityManager.Exists(editEntity) && EntityManager.HasBuffer<ConnectorElement>(editEntity);
                m_BatchReadyFlags[i] = ready;
                if (ready)
                {
                    readyCount++;
                }
            }

            if (readyCount == m_BatchEditEntities.Count)
            {
                m_LastConnectorWaitFrames = m_PhaseWaitFrames;
                m_Phase = BulkPhase.WaitingForConnectorPlayback;
                m_PhaseWaitFrames = 0;
                return;
            }

            m_PhaseWaitFrames++;
            if (m_PhaseWaitFrames < ConnectorWaitFrames)
            {
                return;
            }

            int stalledCount = m_BatchEditEntities.Count - readyCount;
            if (readyCount > 0)
            {
                m_LastConnectorWaitFrames = m_PhaseWaitFrames;
                m_LastBatchTimedOut = true;
                m_ActionHadWarnings = true;
                m_StatusWarningText = "Some intersections are taking longer than usual. Reducing batch size and skipping stalled nodes.";
                BackOffConnectorBatchOnPressure();
                Mod.LogError($"Connector generation timed out for {stalledCount} intersections in the current batch. Applying ready intersections and skipping stalled ones.");
                UpdateBusyStatus();
                m_Phase = BulkPhase.WaitingForConnectorPlayback;
                m_PhaseWaitFrames = 0;
                return;
            }

            m_LastConnectorWaitFrames = m_PhaseWaitFrames;
            m_LastBatchTimedOut = true;
            m_ActionHadWarnings = true;
            m_StatusWarningText = "Connector generation stalled. Reducing batch size and skipping this batch.";
            BackOffConnectorBatchOnPressure();
            Mod.LogError("Connector generation timed out for the current batch. Skipping stalled intersections.");
            FinalizeCurrentBatch();
        }

        private void UpdateWaitingForConnectorPlayback()
        {
            m_PhaseWaitFrames++;
            if (m_PhaseWaitFrames < ConnectorPlaybackFrames)
            {
                return;
            }

            ScheduleCurrentBatchApply();
        }

        private void ScheduleCurrentBatchApply()
        {
            if (!TryGetFakePrefabRef(out Entity fakePrefabRef))
            {
                m_ActionHadWarnings = true;
                m_StatusWarningText = "Traffic connector data was not available for the current batch.";
                Mod.LogError("Traffic fake prefab reference is missing. Cancelling current batch.");
                for (int i = 0; i < m_BatchReadyFlags.Count; i++)
                {
                    m_BatchReadyFlags[i] = false;
                }
                FinalizeCurrentBatch();
                return;
            }

            CompleteDependency();

            int applied = 0;
            for (int i = 0; i < m_BatchEditEntities.Count; i++)
            {
                if (!m_BatchReadyFlags[i])
                {
                    continue;
                }

                Entity editEntity = m_BatchEditEntities[i];
                Entity node = m_BatchNodes[i];
                if (!EntityManager.Exists(editEntity) || !EntityManager.Exists(node) || !EntityManager.HasBuffer<ConnectorElement>(editEntity))
                {
                    m_BatchReadyFlags[i] = false;
                    continue;
                }

                PrepareNodeForEditing(node);

                var edgeData = GetComponentLookup<Edge>(true);
                var deletedData = GetComponentLookup<Deleted>(true);
                var connectorData = GetComponentLookup<Connector>(true);
                var connectionsBuffer = GetBufferLookup<Connection>(true);
                var connectorElementBuffer = GetBufferLookup<ConnectorElement>(true);
                var modifiedConnectionBuffer = GetBufferLookup<ModifiedLaneConnections>(true);
                var generatedConnectionBuffer = GetBufferLookup<GeneratedConnection>(true);
                var connectedEdgeBuffer = GetBufferLookup<ConnectedEdge>(true);
                var laneConnectionsBuffer = GetBufferLookup<TrafficLaneConnection>(false);
                EntityCommandBuffer commandBuffer = new EntityCommandBuffer(Allocator.TempJob);

                LaneConnectorToolSystem.ApplyLaneConnectionsActionJob job = new LaneConnectorToolSystem.ApplyLaneConnectionsActionJob
                {
                    edgeData = edgeData,
                    deletedData = deletedData,
                    connectorData = connectorData,
                    connectionsBuffer = connectionsBuffer,
                    connectorElementBuffer = connectorElementBuffer,
                    modifiedConnectionBuffer = modifiedConnectionBuffer,
                    generatedConnectionBuffer = generatedConnectionBuffer,
                    connectedEdgeBuffer = connectedEdgeBuffer,
                    editIntersectionEntity = editEntity,
                    fakePrefabRef = fakePrefabRef,
                    actionData = new ActionOverlayData
                    {
                        entity = node,
                        mode = ToActionOverlayPreview(m_ActiveAction),
                    },
                    laneConnectionsBuffer = laneConnectionsBuffer,
                    commandBuffer = commandBuffer,
                };

                job.Execute();
                commandBuffer.Playback(EntityManager);
                commandBuffer.Dispose();
                ScheduleNetworkRefresh(node);

                applied++;
            }

            if (applied == 0)
            {
                FinalizeCurrentBatch();
                return;
            }

            m_Phase = BulkPhase.WaitingForApplyPlayback;
            m_PhaseWaitFrames = 0;
        }

        private void UpdateWaitingForApplyPlayback()
        {
            m_PhaseWaitFrames++;
            if (m_PhaseWaitFrames < ApplyPlaybackFrames)
            {
                return;
            }

            FinalizeCurrentBatch();
        }

        private void FinalizeCurrentBatch()
        {
            AdaptConnectorBatchAfterBatch();

            for (int i = 0; i < m_BatchEditEntities.Count; i++)
            {
                if (m_BatchReadyFlags[i])
                {
                    m_ProcessedNodes++;
                    if (m_ActiveUsesExplicitNodes)
                    {
                        m_SuccessfulExplicitNodes.Add(m_BatchNodes[i]);
                    }
                }
                else
                {
                    m_SkippedNodes++;
                }

                CleanupEditEntity(m_BatchEditEntities[i]);
                ReportProgressIfNeeded();
            }

            ClearBatchState();
            UpdateBusyStatus();
        }

        private void ResetNodeToVanilla(Entity node)
        {
            if (EntityManager.HasBuffer<ModifiedLaneConnections>(node))
            {
                DynamicBuffer<ModifiedLaneConnections> modifiedConnections = EntityManager.GetBuffer<ModifiedLaneConnections>(node);
                for (int i = 0; i < modifiedConnections.Length; i++)
                {
                    Entity modifiedConnectionEntity = modifiedConnections[i].modifiedConnections;
                    if (modifiedConnectionEntity != Entity.Null &&
                        EntityManager.Exists(modifiedConnectionEntity) &&
                        !EntityManager.HasComponent<Deleted>(modifiedConnectionEntity))
                    {
                        EntityManager.AddComponent<Deleted>(modifiedConnectionEntity);
                    }
                }

                EntityManager.RemoveComponent<ModifiedLaneConnections>(node);
            }

            if (EntityManager.HasComponent<ModifiedConnections>(node))
            {
                EntityManager.RemoveComponent<ModifiedConnections>(node);
            }

            ScheduleNetworkRefresh(node);
        }

        private static ModUISystem.ActionOverlayPreview ToActionOverlayPreview(GlobalTrafficAction action)
        {
            return action switch
            {
                GlobalTrafficAction.ResetToVanilla => ModUISystem.ActionOverlayPreview.ResetToVanilla,
                GlobalTrafficAction.RemoveAllConnections => ModUISystem.ActionOverlayPreview.RemoveAllConnections,
                GlobalTrafficAction.RemoveUTurns => ModUISystem.ActionOverlayPreview.RemoveUTurns,
                GlobalTrafficAction.RemoveUnsafe => ModUISystem.ActionOverlayPreview.RemoveUnsafe,
                _ => ModUISystem.ActionOverlayPreview.None,
            };
        }

        private void BuildCrosswalkNodeSnapshot()
        {
            m_CrosswalkNodes.Clear();
            using NativeArray<Entity> nodes = m_NodeQuery.ToEntityArray(Allocator.Temp);
            for (int nodeIndex = 0; nodeIndex < nodes.Length; nodeIndex++)
            {
                Entity node = nodes[nodeIndex];
                if (!EntityManager.Exists(node))
                {
                    continue;
                }

                if (!EntityManager.HasBuffer<ConnectedEdge>(node))
                {
                    continue;
                }

                DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
                CrosswalkNodeState state = null;
                for (int i = 0; i < connectedEdges.Length; i++)
                {
                    Entity edgeEntity = connectedEdges[i].m_Edge;
                    if (!TrafficSettingsCrosswalkUtility.IsNonHighwayRoadEdge(EntityManager, edgeEntity))
                    {
                        continue;
                    }

                    if (!TrafficSettingsCrosswalkUtility.TryGetVisualState(EntityManager, node, edgeEntity, out _, out _, out _, out bool supportsCrosswalks, out _, out bool effectiveVisualEnabled, out _, out _))
                    {
                        continue;
                    }

                    if (!supportsCrosswalks)
                    {
                        continue;
                    }

                    state ??= new CrosswalkNodeState();
                    state.CrosswalkCapableEdgeCount++;
                    if (effectiveVisualEnabled)
                    {
                        state.EffectiveVisualCrosswalkCount++;
                    }
                }

                if (state != null &&
                    state.CrosswalkCapableEdgeCount > 0)
                {
                    m_CrosswalkNodes[node] = state;
                }
            }

            if (m_PedestrianLaneQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            using NativeArray<Entity> laneEntities = m_PedestrianLaneQuery.ToEntityArray(Allocator.Temp);
            using NativeArray<NetPedestrianLane> pedestrianLanes = m_PedestrianLaneQuery.ToComponentDataArray<NetPedestrianLane>(Allocator.Temp);
            using NativeArray<Owner> owners = m_PedestrianLaneQuery.ToComponentDataArray<Owner>(Allocator.Temp);
            for (int i = 0; i < laneEntities.Length; i++)
            {
                NetPedestrianLane pedestrianLane = pedestrianLanes[i];
                if ((pedestrianLane.m_Flags & PedestrianLaneFlags.Crosswalk) == 0)
                {
                    continue;
                }

                Entity ownerNode = owners[i].m_Owner;
                if (ownerNode == Entity.Null ||
                    !EntityManager.Exists(ownerNode) ||
                    !EntityManager.HasComponent<Node>(ownerNode))
                {
                    continue;
                }

                if (!m_CrosswalkNodes.TryGetValue(ownerNode, out CrosswalkNodeState state))
                {
                    if (!EntityManager.HasBuffer<ConnectedEdge>(ownerNode))
                    {
                        continue;
                    }

                    state = new CrosswalkNodeState();
                    m_CrosswalkNodes[ownerNode] = state;
                }

                state.Lanes.Add(laneEntities[i]);
                if ((pedestrianLane.m_Flags & PedestrianLaneFlags.Unsafe) != 0)
                {
                    state.UnsafeCrosswalkCount++;
                }
                else
                {
                    state.SafeCrosswalkCount++;
                }
            }

        }

        private bool ApplyCrosswalkActionToNode(Entity node, CrosswalkNodeState nodeState, GlobalTrafficAction action)
        {
            bool changed = false;
            bool changedVisuals = false;
            bool changedUnsafe = false;
            bool isCombinedRemoveAction = action == GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe;
            bool isVisualAction = isCombinedRemoveAction ||
                                  action == GlobalTrafficAction.RemoveAllCrosswalkVisuals ||
                                  action == GlobalTrafficAction.ApplyAllCrosswalkVisuals;
            bool isUnsafeAction = isCombinedRemoveAction ||
                                  action == GlobalTrafficAction.RemoveAllUnsafeCrosswalks ||
                                  action == GlobalTrafficAction.ApplyAllUnsafeCrosswalks;

            if (isVisualAction)
            {
                if (EntityManager.HasBuffer<ConnectedEdge>(node))
                {
                    DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
                    for (int i = 0; i < connectedEdges.Length; i++)
                    {
                        Entity edgeEntity = connectedEdges[i].m_Edge;
                        bool enableVisuals = action == GlobalTrafficAction.ApplyAllCrosswalkVisuals;
                        if (!TrafficSettingsCrosswalkUtility.SetVisualOverride(EntityManager, node, edgeEntity, enableVisuals, out Entity otherNode))
                        {
                            continue;
                        }

                        changed = true;
                        changedVisuals = true;
                        AddUpdatedIfMissing(edgeEntity);
                        if (otherNode != Entity.Null && EntityManager.Exists(otherNode))
                        {
                            AddUpdatedIfMissing(otherNode);
                        }
                    }
                }
            }

            if (isUnsafeAction)
            {
                for (int i = 0; i < nodeState.Lanes.Count; i++)
                {
                    Entity laneEntity = nodeState.Lanes[i];
                    if (!EntityManager.Exists(laneEntity) || !EntityManager.HasComponent<NetPedestrianLane>(laneEntity))
                    {
                        continue;
                    }

                    NetPedestrianLane pedestrianLane = EntityManager.GetComponentData<NetPedestrianLane>(laneEntity);
                    if ((pedestrianLane.m_Flags & PedestrianLaneFlags.Crosswalk) == 0)
                    {
                        continue;
                    }

                    PedestrianLaneFlags updatedFlags = action switch
                    {
                        GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe => pedestrianLane.m_Flags & ~PedestrianLaneFlags.Unsafe,
                        GlobalTrafficAction.RemoveAllUnsafeCrosswalks => pedestrianLane.m_Flags & ~PedestrianLaneFlags.Unsafe,
                        GlobalTrafficAction.ApplyAllUnsafeCrosswalks => pedestrianLane.m_Flags | PedestrianLaneFlags.Unsafe,
                        _ => pedestrianLane.m_Flags,
                    };

                    if (updatedFlags == pedestrianLane.m_Flags)
                    {
                        continue;
                    }

                    pedestrianLane.m_Flags = updatedFlags;
                    EntityManager.SetComponentData(laneEntity, pedestrianLane);
                    changed = true;
                    changedUnsafe = true;
                }
            }

            if (changedVisuals)
            {
                ForceNodePedestrianLaneRefresh(node);
                MarkConnectedNetworkUpdated(node);
                MarkConnectedNetworkBatchesUpdated(node);
                ScheduleNetworkRefresh(node);
            }

            if (changedUnsafe)
            {
                AddUpdatedIfMissing(node);
            }

            return changed;
        }

        private bool IsEligibleNode(Entity node)
        {
            return TrafficSettingsNodeSelection.IsSelectableNode(EntityManager, node);
        }

        private bool IsUnsafeCompatibleNode(Entity node)
        {
            return TrafficSettingsNodeSelection.MeetsBasicTrafficCompatibility(EntityManager, node);
        }

        private bool IsUnsafeFallbackNode(Entity node)
        {
            return IsUnsafeCompatibleNode(node) && !IsEligibleNode(node);
        }

        private static bool ShouldUseUnsafeFallbackForAction(GlobalTrafficAction action)
        {
            return action == GlobalTrafficAction.RemoveUTurns || action == GlobalTrafficAction.RemoveUnsafe;
        }

        private static bool IsCrosswalkAction(GlobalTrafficAction action)
        {
            return action == GlobalTrafficAction.RemoveAllCrosswalkVisuals ||
                   action == GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe ||
                   action == GlobalTrafficAction.ApplyAllCrosswalkVisuals ||
                   action == GlobalTrafficAction.RemoveAllUnsafeCrosswalks ||
                   action == GlobalTrafficAction.ApplyAllUnsafeCrosswalks;
        }

        private static bool ShouldIncludeCrosswalkNodeForAction(CrosswalkNodeState nodeState, GlobalTrafficAction action)
        {
            return action switch
            {
                GlobalTrafficAction.RemoveAllCrosswalkVisuals => nodeState.EffectiveVisualCrosswalkCount > 0,
                GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe => nodeState.EffectiveVisualCrosswalkCount > 0 || nodeState.UnsafeCrosswalkCount > 0,
                GlobalTrafficAction.ApplyAllCrosswalkVisuals => nodeState.CrosswalkCapableEdgeCount > nodeState.EffectiveVisualCrosswalkCount,
                GlobalTrafficAction.RemoveAllUnsafeCrosswalks => nodeState.UnsafeCrosswalkCount > 0,
                GlobalTrafficAction.ApplyAllUnsafeCrosswalks => nodeState.SafeCrosswalkCount > 0,
                _ => false,
            };
        }

        private bool ShouldIncludeNodeForAction(Entity node, GlobalTrafficAction action)
        {
            return action switch
            {
                GlobalTrafficAction.RemoveAllCrosswalkVisuals => m_CrosswalkNodes.TryGetValue(node, out CrosswalkNodeState removeVisualState) && ShouldIncludeCrosswalkNodeForAction(removeVisualState, action),
                GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe => m_CrosswalkNodes.TryGetValue(node, out CrosswalkNodeState removeVisualAndUnsafeState) && ShouldIncludeCrosswalkNodeForAction(removeVisualAndUnsafeState, action),
                GlobalTrafficAction.ApplyAllCrosswalkVisuals => m_CrosswalkNodes.TryGetValue(node, out CrosswalkNodeState applyVisualState) && ShouldIncludeCrosswalkNodeForAction(applyVisualState, action),
                GlobalTrafficAction.RemoveAllUnsafeCrosswalks => m_CrosswalkNodes.TryGetValue(node, out CrosswalkNodeState removeUnsafeState) && ShouldIncludeCrosswalkNodeForAction(removeUnsafeState, action),
                GlobalTrafficAction.ApplyAllUnsafeCrosswalks => m_CrosswalkNodes.TryGetValue(node, out CrosswalkNodeState applyUnsafeState) && ShouldIncludeCrosswalkNodeForAction(applyUnsafeState, action),
                GlobalTrafficAction.RemoveUnsafe => IsUnsafeCompatibleNode(node),
                GlobalTrafficAction.RemoveUTurns => IsEligibleNode(node),
                GlobalTrafficAction.RemoveAllConnections => IsEligibleNode(node),
                GlobalTrafficAction.ResetToVanilla => HasCustomLaneOverrides(node),
                _ => false,
            };
        }

        private void ClearBatchState()
        {
            m_BatchNodes.Clear();
            m_BatchEditEntities.Clear();
            m_BatchReadyFlags.Clear();
            m_Phase = BulkPhase.None;
            m_PhaseWaitFrames = 0;
        }

        private void FinishActiveAction()
        {
            GlobalTrafficAction followUpAction = m_ActiveFollowUpAction;
            bool shouldQueueFollowUp = m_ActiveUsesExplicitNodes && followUpAction != GlobalTrafficAction.None && m_SuccessfulExplicitNodes.Count > 0;
            GlobalTrafficAction completedAction = m_ActiveAction;
            GlobalTrafficAction completedDisplayAction = m_ActiveDisplayAction == GlobalTrafficAction.None ? completedAction : m_ActiveDisplayAction;
            int totalNodes = m_TotalNodes;
            int processedNodes = m_ProcessedNodes;
            int skippedNodes = m_SkippedNodes;
            int displayTotalNodes = m_ActiveDisplayTotalNodes > 0 ? m_ActiveDisplayTotalNodes : totalNodes;
            int displayProcessedBase = m_ActiveDisplayProcessedBase;
            bool completedShowStatus = m_ActiveShowStatus;
            bool actionHadWarnings = m_ActionHadWarnings || skippedNodes > 0;
            m_DefaultCandidateNodes.Clear();
            m_DefaultFallbackUnsafeNodes.Clear();
            m_FallbackUnsafeNodes.Clear();
            m_CrosswalkNodes.Clear();

            if (m_ActiveAction != GlobalTrafficAction.None)
            {
                Mod.LogInfo($"Completed action {m_ActiveAction}. Processed {m_ProcessedNodes}/{m_TotalNodes}, skipped {m_SkippedNodes}.");
            }

            ClearBatchState();
            m_ActiveAction = GlobalTrafficAction.None;
            m_QueuedAction = GlobalTrafficAction.None;
            m_PendingNodes.Clear();
            m_PendingIndex = 0;
            m_TotalNodes = 0;
            m_ProcessedNodes = 0;
            m_SkippedNodes = 0;
            m_ActiveFollowUpAction = GlobalTrafficAction.None;
            m_ActiveUsesExplicitNodes = false;
            m_ActiveShowStatus = false;
            m_ActiveDisplayAction = GlobalTrafficAction.None;
            m_ActiveDisplayTotalNodes = 0;
            m_ActiveDisplayProcessedBase = 0;
            m_ActionHadWarnings = false;
            m_StatusWarningText = string.Empty;
            if (shouldQueueFollowUp)
            {
                if (!QueueExplicitAction(followUpAction, m_SuccessfulExplicitNodes, GlobalTrafficAction.None, completedShowStatus, out string error))
                {
                    if (completedShowStatus)
                    {
                        TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, $"Traffic Settings could not queue the follow-up action: {GetActionLabel(followUpAction)}.");
                    }
                    Mod.LogError($"Failed to queue follow-up action {followUpAction}: {error}");
                }
                else
                {
                    Mod.LogInfo($"Queued follow-up action {followUpAction} for {m_SuccessfulExplicitNodes.Count} intersections.");
                }
            }

            m_SuccessfulExplicitNodes.Clear();

            if (completedShowStatus && IsBusy)
            {
                if (m_QueuedAction != GlobalTrafficAction.None)
                {
                    TrafficSettingsStatusState.ShowBusy(BuildBusyStatusText());
                }
                else
                {
                    TrafficSettingsStatusState.ShowBusy("Traffic Settings\nPreparing the next step...");
                }
                return;
            }

            if (!completedShowStatus)
            {
                return;
            }

            if (totalNodes == 0)
            {
                TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Warning, $"No eligible intersections were found for {GetActionLabel(completedDisplayAction)}.");
                return;
            }

            int displayHandled = displayProcessedBase + processedNodes + skippedNodes;
            int displayRemaining = System.Math.Max(0, displayTotalNodes - displayHandled);
            string summary = $"{GetActionLabel(completedDisplayAction)} finished.\n{displayHandled}/{displayTotalNodes} intersections processed.";
            if (displayRemaining > 0)
            {
                summary += $"\nRemaining: {displayRemaining}.";
            }
            if (skippedNodes > 0)
            {
                summary += $"\nSkipped: {skippedNodes}.";
            }

            TrafficSettingsStatusState.ShowResult(
                actionHadWarnings ? TrafficSettingsStatusKind.Warning : TrafficSettingsStatusKind.Success,
                summary);
        }

        private void ReportProgressIfNeeded()
        {
            NoteProgressAdvance();
            int handled = m_ProcessedNodes + m_SkippedNodes;
            if (handled == 0 || m_TotalNodes == 0)
            {
                return;
            }

            if (handled == m_TotalNodes || (handled % 100) == 0)
            {
                Mod.LogInfo($"Progress {handled}/{m_TotalNodes} for {m_ActiveAction}.");
            }
        }

        private void CleanupEditEntity(Entity editEntity)
        {
            if (editEntity == Entity.Null || !EntityManager.Exists(editEntity))
            {
                return;
            }

            HashSet<Entity> connectionEntities = new HashSet<Entity>();
            if (EntityManager.HasBuffer<ConnectorElement>(editEntity))
            {
                DynamicBuffer<ConnectorElement> connectorElements = EntityManager.GetBuffer<ConnectorElement>(editEntity);
                for (int i = 0; i < connectorElements.Length; i++)
                {
                    Entity connectorEntity = connectorElements[i].entity;
                    if (!EntityManager.Exists(connectorEntity))
                    {
                        continue;
                    }

                    if (EntityManager.HasBuffer<TrafficLaneConnection>(connectorEntity))
                    {
                        DynamicBuffer<TrafficLaneConnection> laneConnections = EntityManager.GetBuffer<TrafficLaneConnection>(connectorEntity);
                        for (int j = 0; j < laneConnections.Length; j++)
                        {
                            Entity connectionEntity = laneConnections[j].connection;
                            if (connectionEntity != Entity.Null && EntityManager.Exists(connectionEntity))
                            {
                                connectionEntities.Add(connectionEntity);
                            }
                        }
                    }

                    EntityManager.DestroyEntity(connectorEntity);
                }
            }

            foreach (Entity connectionEntity in connectionEntities)
            {
                if (EntityManager.Exists(connectionEntity))
                {
                    EntityManager.DestroyEntity(connectionEntity);
                }
            }

            EntityManager.DestroyEntity(editEntity);
        }

        private void PrepareNodeForEditing(Entity node)
        {
            ClearForbiddenTurnUpgrades(node);
            AddUpdatedIfMissing(node);
        }

        private int GetCurrentConnectorBatchSize()
        {
            return m_CurrentConnectorBatchSize;
        }

        private void BackOffConnectorBatchOnPressure()
        {
            m_StableBatchCounter = 0;
            m_CurrentConnectorBatchSize = math.max(MinConnectorBatchSize, m_CurrentConnectorBatchSize / 2);
            m_BatchCooldownFrames = math.max(m_BatchCooldownFrames, TimeoutBatchCooldownFrames);
        }

        private void AdaptCrosswalkBatchAfterBatch(float elapsedSeconds, int handledNodes)
        {
            if (elapsedSeconds >= SlowCrosswalkBatchSeconds)
            {
                m_StableBatchCounter = 0;
                if (m_CurrentConnectorBatchSize > MinConnectorBatchSize)
                {
                    m_CurrentConnectorBatchSize = math.max(MinConnectorBatchSize, m_CurrentConnectorBatchSize / 2);
                }

                m_BatchCooldownFrames = math.max(m_BatchCooldownFrames, SlowBatchCooldownFrames);
                return;
            }

            if (elapsedSeconds <= FastCrosswalkBatchSeconds && handledNodes >= m_CurrentConnectorBatchSize)
            {
                m_StableBatchCounter++;
                if (m_StableBatchCounter >= StableBatchesRequiredForGrowth && m_CurrentConnectorBatchSize < MaxCrosswalkBatchSize)
                {
                    m_CurrentConnectorBatchSize++;
                    m_StableBatchCounter = 0;
                }

                return;
            }

            m_StableBatchCounter = 0;
        }

        private void AdaptConnectorBatchAfterBatch()
        {
            if (m_LastBatchTimedOut)
            {
                return;
            }

            if (m_LastConnectorWaitFrames > SlowConnectorBatchFrames)
            {
                m_StableBatchCounter = 0;
                if (m_CurrentConnectorBatchSize > MinConnectorBatchSize)
                {
                    m_CurrentConnectorBatchSize--;
                }

                m_BatchCooldownFrames = math.max(m_BatchCooldownFrames, SlowBatchCooldownFrames);
                return;
            }

            if (m_LastConnectorWaitFrames <= FastConnectorBatchFrames && m_BatchNodes.Count >= m_CurrentConnectorBatchSize)
            {
                m_StableBatchCounter++;
                if (m_StableBatchCounter >= StableBatchesRequiredForGrowth && m_CurrentConnectorBatchSize < MaxConnectorBatchSize)
                {
                    m_CurrentConnectorBatchSize++;
                    m_StableBatchCounter = 0;
                }

                return;
            }

            m_StableBatchCounter = 0;
            if (m_LastConnectorWaitFrames >= 2 && m_BatchNodes.Count >= 8)
            {
                m_BatchCooldownFrames = math.max(m_BatchCooldownFrames, SlowBatchCooldownFrames);
            }
        }

        private string DescribeBusyState()
        {
            int pendingRemaining = System.Math.Max(0, m_PendingNodes.Count - m_PendingIndex);
            return $"Active={m_ActiveAction}, Queued={m_QueuedAction}, Deferred={m_DeferredExplicitActions.Count}, Phase={m_Phase}, BatchSize={m_CurrentConnectorBatchSize}, Cooldown={m_BatchCooldownFrames}, BatchNodes={m_BatchNodes.Count}, PendingRemaining={pendingRemaining}";
        }

        private void BeginActionStatusTracking()
        {
            m_ActionHadWarnings = false;
            m_StatusWarningText = string.Empty;
            m_LastProgressRealtime = UnityEngine.Time.realtimeSinceStartup;
        }

        private void NoteProgressAdvance()
        {
            m_LastProgressRealtime = UnityEngine.Time.realtimeSinceStartup;
            m_StatusWarningText = string.Empty;
        }

        private void UpdateBusyStatus()
        {
            if (!m_ActiveShowStatus || !IsBusy)
            {
                return;
            }

            TrafficSettingsStatusState.ShowBusy(BuildBusyStatusText());
        }

        private string BuildBusyStatusText()
        {
            GlobalTrafficAction statusAction = m_ActiveAction != GlobalTrafficAction.None
                ? (m_ActiveDisplayAction == GlobalTrafficAction.None ? m_ActiveAction : m_ActiveDisplayAction)
                : (m_QueuedDisplayAction == GlobalTrafficAction.None ? m_QueuedAction : m_QueuedDisplayAction);
            StringBuilder builder = new StringBuilder(192);
            builder.Append("Action: ").Append(GetActionLabel(statusAction));

            if (m_ActiveAction == GlobalTrafficAction.None)
            {
                builder.AppendLine();
                builder.Append("Preparing intersections...");
                if (m_DeferredExplicitActions.Count > 0)
                {
                    builder.AppendLine();
                    builder.Append("Queued follow-up steps: ").Append(m_DeferredExplicitActions.Count);
                }

                return builder.ToString();
            }

            int handled = m_ActiveDisplayProcessedBase + m_ProcessedNodes + m_SkippedNodes;
            int total = System.Math.Max(m_ActiveDisplayTotalNodes > 0 ? m_ActiveDisplayTotalNodes : m_TotalNodes, handled);
            int remaining = System.Math.Max(0, total - handled);

            builder.AppendLine();
            builder.Append(handled).Append('/').Append(total).Append(" intersections processed");
            if (remaining > 0)
            {
                builder.Append(" | Remaining: ").Append(remaining);
            }

            builder.AppendLine();
            builder.Append("Phase: ").Append(GetPhaseLabel());

            if (m_ActiveAction != GlobalTrafficAction.ResetToVanilla)
            {
                builder.AppendLine();
                builder.Append("Batch size: ").Append(m_BatchNodes.Count > 0 ? m_BatchNodes.Count : m_CurrentConnectorBatchSize);
            }

            if (m_BatchCooldownFrames > 0)
            {
                builder.AppendLine();
                builder.Append("Cooldown: ").Append(m_BatchCooldownFrames).Append(" frame(s)");
            }

            float idleSeconds = UnityEngine.Time.realtimeSinceStartup - m_LastProgressRealtime;
            if (idleSeconds >= SlowProgressWarningSeconds)
            {
                builder.AppendLine();
                builder.Append("Current batch is taking longer than usual");
                if (idleSeconds >= 1f)
                {
                    builder.Append(" (").Append((int)System.Math.Ceiling(idleSeconds)).Append("s without progress)");
                }
                builder.Append('.');
            }

            if (!string.IsNullOrWhiteSpace(m_StatusWarningText))
            {
                builder.AppendLine();
                builder.Append(m_StatusWarningText);
            }

            return builder.ToString();
        }

        private string GetPhaseLabel()
        {
            if (IsCrosswalkAction(m_ActiveAction))
            {
                return m_BatchCooldownFrames > 0 ? "Cooling down" : "Applying crosswalk changes";
            }

            if (m_ActiveAction == GlobalTrafficAction.ResetToVanilla)
            {
                return "Applying reset";
            }

            if (m_Phase == BulkPhase.None && m_BatchCooldownFrames > 0)
            {
                return "Cooling down";
            }

            return m_Phase switch
            {
                BulkPhase.WaitingForConnectors => "Waiting for connectors",
                BulkPhase.WaitingForConnectorPlayback => "Waiting for connector playback",
                BulkPhase.WaitingForApplyPlayback => "Applying lane changes",
                _ => "Preparing batch",
            };
        }

        private static string GetActionLabel(GlobalTrafficAction action)
        {
            return action switch
            {
                GlobalTrafficAction.RemoveAllConnections => "Remove All Connections",
                GlobalTrafficAction.RemoveUTurns => "Remove U-Turns",
                GlobalTrafficAction.RemoveUnsafe => "Remove Unsafe Connections",
                GlobalTrafficAction.ResetToVanilla => "Reset to Vanilla",
                GlobalTrafficAction.RemoveAllCrosswalkVisuals => "Remove All Crosswalks",
                GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe => "Remove All Crosswalks",
                GlobalTrafficAction.ApplyAllCrosswalkVisuals => "Apply All Crosswalks",
                GlobalTrafficAction.RemoveAllUnsafeCrosswalks => "Remove All Invisible Crossings",
                GlobalTrafficAction.ApplyAllUnsafeCrosswalks => "Apply All Invisible Crossings",
                _ => "Traffic Settings",
            };
        }

        private void ClearForbiddenTurnUpgrades(Entity node)
        {
            if (!EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                return;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (!EntityManager.Exists(edgeEntity) || !EntityManager.HasComponent<Upgraded>(edgeEntity) || !EntityManager.HasComponent<Edge>(edgeEntity))
                {
                    continue;
                }

                Edge edge = EntityManager.GetComponentData<Edge>(edgeEntity);
                Upgraded upgraded = EntityManager.GetComponentData<Upgraded>(edgeEntity);
                bool changed = false;
                Entity otherNode = Entity.Null;

                if (edge.m_Start == node)
                {
                    CompositionFlags.Side previous = upgraded.m_Flags.m_Left;
                    upgraded.m_Flags.m_Left &= ~(CompositionFlags.Side.ForbidStraight | CompositionFlags.Side.ForbidLeftTurn | CompositionFlags.Side.ForbidRightTurn);
                    changed = previous != upgraded.m_Flags.m_Left;
                    otherNode = edge.m_End;
                }
                else if (edge.m_End == node)
                {
                    CompositionFlags.Side previous = upgraded.m_Flags.m_Right;
                    upgraded.m_Flags.m_Right &= ~(CompositionFlags.Side.ForbidStraight | CompositionFlags.Side.ForbidLeftTurn | CompositionFlags.Side.ForbidRightTurn);
                    changed = previous != upgraded.m_Flags.m_Right;
                    otherNode = edge.m_Start;
                }

                if (!changed)
                {
                    continue;
                }

                if (upgraded.m_Flags.Equals(default(CompositionFlags)))
                {
                    EntityManager.RemoveComponent<Upgraded>(edgeEntity);
                }
                else
                {
                    EntityManager.SetComponentData(edgeEntity, upgraded);
                }

                AddUpdatedIfMissing(edgeEntity);
                if (otherNode != Entity.Null && EntityManager.Exists(otherNode))
                {
                    AddUpdatedIfMissing(otherNode);
                }
            }
        }

        private void MarkConnectedNetworkUpdated(Entity node)
        {
            AddUpdatedIfMissing(node);
            if (!EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                return;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (!EntityManager.Exists(edgeEntity) || !EntityManager.HasComponent<Edge>(edgeEntity))
                {
                    continue;
                }

                AddUpdatedIfMissing(edgeEntity);
                Edge edge = EntityManager.GetComponentData<Edge>(edgeEntity);
                Entity otherNode = edge.m_Start == node ? edge.m_End : edge.m_Start;
                if (otherNode != Entity.Null && EntityManager.Exists(otherNode))
                {
                    AddUpdatedIfMissing(otherNode);
                }
            }
        }

        private void AddUpdatedIfMissing(Entity entity)
        {
            if (!EntityManager.HasComponent<Updated>(entity))
            {
                EntityManager.AddComponent<Updated>(entity);
            }
        }

        private void AddBatchesUpdatedIfMissing(Entity entity)
        {
            if (!EntityManager.HasComponent<BatchesUpdated>(entity))
            {
                EntityManager.AddComponent<BatchesUpdated>(entity);
            }
        }

        private void MarkConnectedNetworkBatchesUpdated(Entity node)
        {
            AddBatchesUpdatedIfMissing(node);
            if (!EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                return;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (!EntityManager.Exists(edgeEntity) || !EntityManager.HasComponent<Edge>(edgeEntity))
                {
                    continue;
                }

                AddBatchesUpdatedIfMissing(edgeEntity);
                Edge edge = EntityManager.GetComponentData<Edge>(edgeEntity);
                Entity otherNode = edge.m_Start == node ? edge.m_End : edge.m_Start;
                if (otherNode != Entity.Null && EntityManager.Exists(otherNode))
                {
                    AddBatchesUpdatedIfMissing(otherNode);
                }
            }
        }

        private void ScheduleNetworkRefresh(Entity node)
        {
            if (!EntityManager.Exists(node))
            {
                return;
            }

            if (EntityManager.HasComponent<TrafficSettingsNeedsRefresh>(node))
            {
                TrafficSettingsNeedsRefresh refresh = EntityManager.GetComponentData<TrafficSettingsNeedsRefresh>(node);
                if (refresh.FramesRemaining < CrosswalkRefreshFrames)
                {
                    refresh.FramesRemaining = CrosswalkRefreshFrames;
                    EntityManager.SetComponentData(node, refresh);
                }
            }
            else
            {
                EntityManager.AddComponentData(node, new TrafficSettingsNeedsRefresh
                {
                    FramesRemaining = CrosswalkRefreshFrames,
                });
            }
        }

        private void ForceNodePedestrianLaneRefresh(Entity node)
        {
            if (!EntityManager.Exists(node) || !EntityManager.HasBuffer<NetSubLane>(node))
            {
                return;
            }

            DynamicBuffer<NetSubLane> subLanes = EntityManager.GetBuffer<NetSubLane>(node);
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!EntityManager.Exists(subLane) ||
                    !EntityManager.HasComponent<NetPedestrianLane>(subLane) ||
                    EntityManager.HasComponent<Deleted>(subLane))
                {
                    continue;
                }

                EntityManager.AddComponent<Deleted>(subLane);
            }
        }

        private bool TryGetFakePrefabRef(out Entity fakePrefabRef)
        {
            fakePrefabRef = Entity.Null;
            if (s_FakePrefabRefField == null)
            {
                return false;
            }

            object value = s_FakePrefabRefField.GetValue(null);
            if (value is Entity entity && entity != Entity.Null)
            {
                fakePrefabRef = entity;
                return true;
            }

            return false;
        }
    }

    public partial class TrafficSettingsRefreshSystem : GameSystemBase
    {
        private EntityQuery m_RefreshQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_RefreshQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Node>(),
                    ComponentType.ReadOnly<TrafficSettingsNeedsRefresh>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });

            RequireForUpdate(m_RefreshQuery);
        }

        protected override void OnUpdate()
        {
            using NativeArray<Entity> nodes = m_RefreshQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < nodes.Length; i++)
            {
                Entity node = nodes[i];
                if (!EntityManager.Exists(node))
                {
                    continue;
                }

                MarkExtendedNetworkDirty(node);

                TrafficSettingsNeedsRefresh refresh = EntityManager.GetComponentData<TrafficSettingsNeedsRefresh>(node);
                if (refresh.FramesRemaining > 1)
                {
                    refresh.FramesRemaining--;
                    EntityManager.SetComponentData(node, refresh);
                }
                else
                {
                    EntityManager.RemoveComponent<TrafficSettingsNeedsRefresh>(node);
                }
            }
        }

        private void AddUpdatedIfMissing(Entity entity)
        {
            if (!EntityManager.HasComponent<Updated>(entity))
            {
                EntityManager.AddComponent<Updated>(entity);
            }
        }

        private void AddBatchesUpdatedIfMissing(Entity entity)
        {
            if (!EntityManager.HasComponent<BatchesUpdated>(entity))
            {
                EntityManager.AddComponent<BatchesUpdated>(entity);
            }
        }

        private void MarkExtendedNetworkDirty(Entity node)
        {
            AddUpdatedIfMissing(node);
            AddBatchesUpdatedIfMissing(node);
            if (!EntityManager.HasBuffer<ConnectedEdge>(node))
            {
                return;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (!EntityManager.Exists(edgeEntity) || !EntityManager.HasComponent<Edge>(edgeEntity))
                {
                    continue;
                }

                AddUpdatedIfMissing(edgeEntity);
                AddBatchesUpdatedIfMissing(edgeEntity);

                Edge edge = EntityManager.GetComponentData<Edge>(edgeEntity);
                Entity otherNode = edge.m_Start == node ? edge.m_End : edge.m_Start;
                if (otherNode == Entity.Null || !EntityManager.Exists(otherNode))
                {
                    continue;
                }

                AddUpdatedIfMissing(otherNode);
                AddBatchesUpdatedIfMissing(otherNode);

                if (!EntityManager.HasBuffer<ConnectedEdge>(otherNode))
                {
                    continue;
                }

                DynamicBuffer<ConnectedEdge> neighborEdges = EntityManager.GetBuffer<ConnectedEdge>(otherNode);
                for (int j = 0; j < neighborEdges.Length; j++)
                {
                    Entity neighborEdge = neighborEdges[j].m_Edge;
                    if (!EntityManager.Exists(neighborEdge) || !EntityManager.HasComponent<Edge>(neighborEdge))
                    {
                        continue;
                    }

                    AddUpdatedIfMissing(neighborEdge);
                    AddBatchesUpdatedIfMissing(neighborEdge);

                    Edge neighborEdgeData = EntityManager.GetComponentData<Edge>(neighborEdge);
                    Entity farNode = neighborEdgeData.m_Start == otherNode ? neighborEdgeData.m_End : neighborEdgeData.m_Start;
                    if (farNode != Entity.Null && EntityManager.Exists(farNode))
                    {
                        AddUpdatedIfMissing(farNode);
                        AddBatchesUpdatedIfMissing(farNode);
                    }
                }
            }
        }
    }
}

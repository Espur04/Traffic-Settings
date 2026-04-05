using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using Colossal.IO.AssetDatabase;
using Game;
using Game.Common;
using Game.Modding;
using Game.Net;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Tools;
using Traffic.CommonData;
using Traffic.Components;
using Traffic.Components.LaneConnections;
using Traffic.Systems.LaneConnections;
using Traffic.Tools;
using Traffic.UISystems;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using NetSubLane = Game.Net.SubLane;
using Temp = Game.Tools.Temp;
using TrafficLaneConnection = Traffic.Components.LaneConnections.LaneConnection;

namespace Traffic_Settings
{
    public class Mod : IMod
    {
        public const string DisplayVersion = "1.0.4";
        private static Setting m_Instance;
        private UnityEngine.GameObject m_StatusUiObject;
        private UnityEngine.GameObject m_DebugUiObject;

        internal static Setting Settings => m_Instance;

        public void OnLoad(UpdateSystem updateSystem)
        {
            LogInfo(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                LogInfo($"Current mod asset at {asset.path}");
            }

            m_Instance = new Setting(this, false);
            Setting defaults = new Setting(this, true);
            defaults.SetDefaults();
            AssetDatabase.global.LoadSettings(nameof(Traffic_Settings), m_Instance, defaults);
            ModLocalization.Initialize(m_Instance);
            m_Instance.NormalizeLoadedDefaults();
            m_Instance.ApplyLoadedSettings();
            m_Instance.RegisterInOptionsUI();

            if (!IsTrafficModEnabled())
            {
                LogError("Traffic Settings now depends on the Traffic mod.");
                LogError("Enable the Traffic mod before using Traffic Settings.");
                return;
            }

            TrafficSettingsStatusState.Clear();
            if (m_StatusUiObject == null)
            {
                m_StatusUiObject = new UnityEngine.GameObject(nameof(TrafficSettingsStatusUI))
                {
                    hideFlags = UnityEngine.HideFlags.DontSave,
                };
                UnityEngine.Object.DontDestroyOnLoad(m_StatusUiObject);
                m_StatusUiObject.AddComponent<TrafficSettingsStatusUI>();
                m_StatusUiObject.SetActive(true);
            }

            updateSystem.UpdateAt<TrafficSettingsApplySystem>(SystemUpdatePhase.Modification5);
            updateSystem.UpdateBefore<TrafficSettingsApplySystem, GenerateConnectorsSystem>(SystemUpdatePhase.Modification5);
            updateSystem.UpdateAt<TrafficSettingsRefreshSystem>(SystemUpdatePhase.Modification3);
            updateSystem.UpdateBefore<TrafficSettingsRefreshSystem, Game.Net.CompositionSelectSystem>(SystemUpdatePhase.Modification3);
            LogInfo("Traffic Settings extension enabled.");
        }

        public void OnDispose()
        {
            LogInfo(nameof(OnDispose));

            if (m_Instance != null)
            {
                m_Instance.UnregisterInOptionsUI();
                m_Instance.Unload();
                m_Instance = null;
            }

            if (m_StatusUiObject != null)
            {
                UnityEngine.Object.Destroy(m_StatusUiObject);
                m_StatusUiObject = null;
            }

            if (m_DebugUiObject != null)
            {
                UnityEngine.Object.Destroy(m_DebugUiObject);
                m_DebugUiObject = null;
            }

            TrafficSettingsStatusState.Clear();
            ModLocalization.Dispose();
        }

        [Conditional("TRAFFIC_SETTINGS_VERBOSE_LOGS")]
        public static void LogInfo(string message)
        {
            UnityEngine.Debug.Log($"[Traffic Settings] {message}");
        }

        public static void LogError(string message)
        {
            UnityEngine.Debug.LogError($"[Traffic Settings] {message}");
        }

        internal static void GetNewIntersectionDefaultActions(out GlobalTrafficAction primary, out GlobalTrafficAction followUp)
        {
            if (m_Instance == null)
            {
                primary = GlobalTrafficAction.None;
                followUp = GlobalTrafficAction.None;
                return;
            }

            m_Instance.GetNewIntersectionDefaultActions(out primary, out followUp);
        }

        internal static void GetNewIntersectionCrosswalkDefaultAction(out GlobalTrafficAction action)
        {
            if (m_Instance == null)
            {
                action = GlobalTrafficAction.None;
                return;
            }

            m_Instance.GetNewIntersectionCrosswalkDefaultAction(out action);
        }

        private static bool IsTrafficModEnabled()
        {
            foreach (string mod in GameManager.instance.modManager.ListModsEnabled())
            {
                if (mod.StartsWith("Traffic, Version", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

    internal partial class LegacyTrafficSettingsApplySystem : GameSystemBase
    {
        private const int ToolActivationWaitFrames = 20;
        private const int SelectionWaitFrames = 24;
        private const int QuickActionWaitFrames = 60;

        private static readonly FieldInfo s_SelectedNodeField = typeof(LaneConnectorToolSystem)
            .GetField("_selectedNode", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo s_StateField = typeof(LaneConnectorToolSystem)
            .GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_CleanupIntersectionHelpersMethod = typeof(LaneConnectorToolSystem)
            .GetMethod("CleanupIntersectionHelpers", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_CleanupEditIntersectionMethod = typeof(LaneConnectorToolSystem)
            .GetMethod("CleanupEditIntersection", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_ToggleToolManagedMethod = typeof(LaneConnectorToolSystem)
            .GetMethod("ToggleToolManaged", BindingFlags.Instance | BindingFlags.NonPublic);

        private EntityQuery m_NodeQuery;
        private EntityQuery m_ResetNodeQuery;
        private EntityQuery m_ExternalEditIntersectionQuery;

        private ToolSystem m_ToolSystem;
        private DefaultToolSystem m_DefaultToolSystem;
        private ModUISystem m_TrafficUiSystem;
        private LaneConnectorToolSystem m_LaneConnectorToolSystem;
        private ToolBaseSystem m_PreviousActiveTool;

        private readonly List<Entity> m_PendingNodes = new List<Entity>();
        private GlobalTrafficAction m_ActiveAction;
        private GlobalTrafficAction m_QueuedAction;
        private Entity m_ActiveNode;
        private Entity m_ActiveEditEntity;
        private NodeExecutionPhase m_NodePhase;
        private int m_NodePhaseWaitFrames;
        private int m_PendingIndex;
        private int m_TotalNodes;
        private int m_ProcessedNodes;
        private int m_SkippedNodes;

        private enum NodeExecutionPhase
        {
            None,
            WaitingForToolActivation,
            WaitingForSelection,
            WaitingForQuickAction,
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

            if (!TryResolveTrafficSystems())
            {
                error = "Traffic systems are not available yet. Load a save first.";
                return false;
            }

            if (m_ActiveAction != GlobalTrafficAction.None || m_QueuedAction != GlobalTrafficAction.None || m_ActiveNode != Entity.Null || m_ActiveEditEntity != Entity.Null)
            {
                error = "Another bulk action is already running.";
                return false;
            }

            if (!m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                error = "Traffic lane connector tool is already editing an intersection. Close it before running a global action.";
                return false;
            }

            m_QueuedAction = action;
            error = null;
            return true;
        }

        protected override void OnUpdate()
        {
            if (m_ActiveAction == GlobalTrafficAction.None)
            {
                TryBeginQueuedAction();
            }

            if (m_ActiveAction == GlobalTrafficAction.None)
            {
                return;
            }

            if (m_ActiveNode == Entity.Null)
            {
                if (!TryStartNextNode())
                {
                    FinishActiveAction();
                }

                return;
            }

            if (!EntityManager.Exists(m_ActiveNode))
            {
                SkipActiveNode($"Active node {m_ActiveNode} no longer exists.");
                return;
            }

            UpdateActiveNode();
        }

        private void TryBeginQueuedAction()
        {
            if (m_QueuedAction == GlobalTrafficAction.None)
            {
                return;
            }

            if (!TryResolveTrafficSystems())
            {
                Mod.LogError("Traffic systems are not available. Global action cancelled.");
                m_QueuedAction = GlobalTrafficAction.None;
                return;
            }

            if (!m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                Mod.LogError("Traffic lane connector tool is already editing an intersection. Global action cancelled.");
                m_QueuedAction = GlobalTrafficAction.None;
                return;
            }

            m_PendingNodes.Clear();
            m_PendingIndex = 0;
            m_TotalNodes = 0;
            m_ProcessedNodes = 0;
            m_SkippedNodes = 0;
            m_ActiveAction = m_QueuedAction;
            m_QueuedAction = GlobalTrafficAction.None;
            m_PreviousActiveTool = m_ToolSystem?.activeTool ?? m_DefaultToolSystem;

            if (m_ActiveAction == GlobalTrafficAction.ResetToVanilla)
            {
                CollectResetNodes(m_PendingNodes);
            }
            else
            {
                CollectEligibleNodes(m_PendingNodes);
            }

            if (m_PendingNodes.Count == 0)
            {
                Mod.LogInfo($"No eligible intersections found for action {m_ActiveAction}.");
                FinishActiveAction();
                return;
            }

            m_TotalNodes = m_PendingNodes.Count;
            Mod.LogInfo($"Queued action {m_ActiveAction} for {m_PendingNodes.Count} intersections.");
        }

        private void CollectEligibleNodes(List<Entity> result)
        {
            using NativeArray<Entity> nodes = m_NodeQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < nodes.Length; i++)
            {
                Entity node = nodes[i];
                if (!EntityManager.Exists(node) ||
                    EntityManager.HasComponent<Roundabout>(node) ||
                    IsMoveableBridgeNode(node) ||
                    !EntityManager.HasBuffer<ConnectedEdge>(node) ||
                    !EntityManager.HasBuffer<NetSubLane>(node))
                {
                    continue;
                }

                DynamicBuffer<ConnectedEdge> connectedEdges = EntityManager.GetBuffer<ConnectedEdge>(node);
                DynamicBuffer<NetSubLane> subLanes = EntityManager.GetBuffer<NetSubLane>(node);
                if (connectedEdges.Length < 2 || subLanes.IsEmpty || !HasCompatibleEdges(connectedEdges))
                {
                    continue;
                }

                result.Add(node);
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

        private bool TryStartNextNode()
        {
            while (m_PendingIndex < m_PendingNodes.Count)
            {
                Entity node = m_PendingNodes[m_PendingIndex++];
                if (!EntityManager.Exists(node))
                {
                    continue;
                }

                m_ActiveNode = node;
                m_NodePhase = NodeExecutionPhase.WaitingForToolActivation;
                m_NodePhaseWaitFrames = 0;

                ActivateTrafficLaneConnectorTool();

                return true;
            }

            return false;
        }

        private void UpdateActiveNode()
        {
            if (!TryResolveTrafficSystems())
            {
                SkipActiveNode("Traffic tool systems are not available.");
                return;
            }

            switch (m_NodePhase)
            {
                case NodeExecutionPhase.WaitingForToolActivation:
                    UpdateWaitingForToolActivation();
                    break;
                case NodeExecutionPhase.WaitingForSelection:
                    UpdateWaitingForSelection();
                    break;
                case NodeExecutionPhase.WaitingForQuickAction:
                    UpdateWaitingForQuickAction();
                    break;
                default:
                    SkipActiveNode($"Unexpected node phase {m_NodePhase}.");
                    break;
            }
        }

        private void UpdateWaitingForToolActivation()
        {
            if (m_ToolSystem.activeTool == m_LaneConnectorToolSystem && m_LaneConnectorToolSystem.Enabled)
            {
                if (!m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
                {
                    m_NodePhaseWaitFrames++;
                    if (m_NodePhaseWaitFrames >= ToolActivationWaitFrames)
                    {
                        SkipActiveNode("Traffic lane connector tool is still busy with a previous intersection.");
                    }
                    return;
                }

                if (!PrepareNodeForTrafficTool(m_ActiveNode))
                {
                    SkipActiveNode($"Traffic tool failed to prepare node {m_ActiveNode}.");
                    return;
                }

                m_NodePhase = NodeExecutionPhase.WaitingForSelection;
                m_NodePhaseWaitFrames = 0;
                return;
            }

            m_NodePhaseWaitFrames++;
            if (m_NodePhaseWaitFrames >= ToolActivationWaitFrames)
            {
                SkipActiveNode("Traffic lane connector tool did not become ready.");
            }
        }

        private void UpdateWaitingForSelection()
        {
            Entity editEntity = Entity.Null;
            bool selectionReady =
                m_LaneConnectorToolSystem.SelectedNode == m_ActiveNode &&
                TryGetTrafficEditIntersection(m_ActiveNode, out editEntity) &&
                EntityManager.HasBuffer<ConnectorElement>(editEntity);

            if (selectionReady)
            {
                m_ActiveEditEntity = editEntity;
                StartQuickAction();
                return;
            }

            m_NodePhaseWaitFrames++;
            if (m_NodePhaseWaitFrames >= SelectionWaitFrames)
            {
                SkipActiveNode($"Traffic tool connector generation timed out for node {m_ActiveNode}.");
            }
        }

        private void UpdateWaitingForQuickAction()
        {
            if (m_LaneConnectorToolSystem.ToolMode != LaneConnectorToolSystem.Mode.ApplyQuickModifications)
            {
                CompleteActiveNode();
                return;
            }

            m_NodePhaseWaitFrames++;
            if (m_NodePhaseWaitFrames >= QuickActionWaitFrames)
            {
                SkipActiveNode($"Traffic quick action timed out for node {m_ActiveNode}.");
            }
        }

        private void StartQuickAction()
        {
            m_TrafficUiSystem.SelectedIntersection = new ModUISystem.SelectedIntersectionData { entity = m_ActiveNode };
            m_TrafficUiSystem.SetActionOverlayPreviewState(ToActionOverlayPreview(m_ActiveAction));
            m_TrafficUiSystem.ApplyActionOverlayPreview();
            m_LaneConnectorToolSystem.ToolMode = LaneConnectorToolSystem.Mode.ApplyQuickModifications;
            m_NodePhase = NodeExecutionPhase.WaitingForQuickAction;
            m_NodePhaseWaitFrames = 0;
        }

        private void ActivateTrafficLaneConnectorTool()
        {
            if (m_ToolSystem != null && m_LaneConnectorToolSystem != null && m_ToolSystem.activeTool != m_LaneConnectorToolSystem)
            {
                m_ToolSystem.activeTool = m_LaneConnectorToolSystem;
            }
        }

        private bool PrepareNodeForTrafficTool(Entity node)
        {
            if (s_SelectedNodeField == null || s_StateField == null || m_LaneConnectorToolSystem == null)
            {
                return false;
            }

            try
            {
                if (s_CleanupIntersectionHelpersMethod != null)
                {
                    s_CleanupIntersectionHelpersMethod.Invoke(m_LaneConnectorToolSystem, null);
                }

                if (s_CleanupEditIntersectionMethod != null)
                {
                    s_CleanupEditIntersectionMethod.Invoke(m_LaneConnectorToolSystem, null);
                }

                if (s_ToggleToolManagedMethod != null)
                {
                    s_ToggleToolManagedMethod.Invoke(m_LaneConnectorToolSystem, new object[] { node });
                }

                m_LaneConnectorToolSystem.ToolMode = LaneConnectorToolSystem.Mode.Default;
                s_StateField.SetValue(m_LaneConnectorToolSystem, LaneConnectorToolSystem.State.SelectingSourceConnector);
                s_SelectedNodeField.SetValue(m_LaneConnectorToolSystem, node);
                m_TrafficUiSystem.SelectedIntersection = new ModUISystem.SelectedIntersectionData { entity = node };

                PrepareNodeForEditing(node);

                Entity editEntity = EntityManager.CreateEntity();
                EntityManager.AddComponentData(editEntity, new EditIntersection { node = node });
                EntityManager.AddComponent<EditLaneConnections>(editEntity);
                EntityManager.AddComponent<Updated>(editEntity);
                m_ActiveEditEntity = editEntity;
                return true;
            }
            catch (Exception ex)
            {
                Mod.LogError($"Traffic node preparation failed: {ex}");
            }

            return false;
        }

        private void CompleteActiveNode()
        {
            ClearTrafficOverlay();
            m_ProcessedNodes++;
            if (m_ProcessedNodes == m_TotalNodes || (m_ProcessedNodes % 100) == 0)
            {
                Mod.LogInfo($"Progress {m_ProcessedNodes}/{m_TotalNodes} for {m_ActiveAction}.");
            }

            ResetTrafficToolAfterNode();
            ResetActiveNodeState();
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

        private bool IsMoveableBridgeNode(Entity node)
        {
            if (!EntityManager.HasComponent<TrafficLights>(node))
            {
                return false;
            }

            TrafficLights trafficLights = EntityManager.GetComponentData<TrafficLights>(node);
            return (trafficLights.m_Flags & TrafficLightFlags.MoveableBridge) != 0;
        }

        private bool HasCompatibleEdges(DynamicBuffer<ConnectedEdge> connectedEdges)
        {
            int compatibleEdgeCount = 0;
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (!EntityManager.Exists(edgeEntity) || !EntityManager.HasComponent<Composition>(edgeEntity))
                {
                    continue;
                }

                Composition composition = EntityManager.GetComponentData<Composition>(edgeEntity);
                if (!EntityManager.HasBuffer<NetCompositionLane>(composition.m_Edge))
                {
                    continue;
                }

                DynamicBuffer<NetCompositionLane> lanes = EntityManager.GetBuffer<NetCompositionLane>(composition.m_Edge);
                for (int laneIndex = 0; laneIndex < lanes.Length; laneIndex++)
                {
                    if ((lanes[laneIndex].m_Flags & (LaneFlags.Road | LaneFlags.Track)) != 0)
                    {
                        compatibleEdgeCount++;
                        break;
                    }
                }
            }

            return compatibleEdgeCount >= 2;
        }

        private void SkipActiveNode(string message)
        {
            Mod.LogError(message);
            ClearTrafficOverlay();
            m_SkippedNodes++;
            ResetTrafficToolAfterNode();
            ResetActiveNodeState();
        }

        private void ClearTrafficOverlay()
        {
            if (m_TrafficUiSystem != null)
            {
                m_TrafficUiSystem.SetActionOverlayPreviewState(ModUISystem.ActionOverlayPreview.None);
            }
        }

        private void ResetActiveNodeState()
        {
            m_ActiveNode = Entity.Null;
            m_ActiveEditEntity = Entity.Null;
            m_NodePhase = NodeExecutionPhase.None;
            m_NodePhaseWaitFrames = 0;
        }

        private void FinishActiveAction()
        {
            if (m_ActiveAction != GlobalTrafficAction.None)
            {
                Mod.LogInfo($"Completed action {m_ActiveAction}. Processed {m_ProcessedNodes}/{m_TotalNodes}, skipped {m_SkippedNodes}.");
            }

            m_ActiveAction = GlobalTrafficAction.None;
            m_QueuedAction = GlobalTrafficAction.None;
            m_PendingNodes.Clear();
            m_PendingIndex = 0;
            m_TotalNodes = 0;
            m_ProcessedNodes = 0;
            m_SkippedNodes = 0;
            RestorePreviousTool();
            ResetActiveNodeState();
        }

        private void RestorePreviousTool()
        {
            ClearTrafficOverlay();

            TryResolveTrafficSystems();

            if (m_ToolSystem == null)
            {
                m_PreviousActiveTool = null;
                return;
            }

            ToolBaseSystem restoreTool = m_PreviousActiveTool;
            if (restoreTool == null || restoreTool == m_LaneConnectorToolSystem)
            {
                restoreTool = m_DefaultToolSystem;
            }

            if (restoreTool != null && m_ToolSystem.activeTool != restoreTool)
            {
                m_ToolSystem.activeTool = restoreTool;
            }

            m_PreviousActiveTool = null;
        }

        private void ResetTrafficToolAfterNode()
        {
            if (!TryResolveTrafficSystems())
            {
                return;
            }

            if (s_SelectedNodeField != null)
            {
                s_SelectedNodeField.SetValue(m_LaneConnectorToolSystem, Entity.Null);
            }

            if (s_StateField != null)
            {
                s_StateField.SetValue(m_LaneConnectorToolSystem, LaneConnectorToolSystem.State.SelectingSourceConnector);
            }

            m_LaneConnectorToolSystem.ToolMode = LaneConnectorToolSystem.Mode.Default;

            if (s_CleanupIntersectionHelpersMethod != null)
            {
                s_CleanupIntersectionHelpersMethod.Invoke(m_LaneConnectorToolSystem, null);
            }

            if (s_CleanupEditIntersectionMethod != null)
            {
                s_CleanupEditIntersectionMethod.Invoke(m_LaneConnectorToolSystem, null);
            }

            if (s_ToggleToolManagedMethod != null)
            {
                s_ToggleToolManagedMethod.Invoke(m_LaneConnectorToolSystem, new object[] { Entity.Null });
            }

            if (m_TrafficUiSystem != null)
            {
                m_TrafficUiSystem.SelectedIntersection = default;
            }
        }

        private void PrepareNodeForEditing(Entity node)
        {
            if (!EntityManager.HasComponent<ModifiedConnections>(node))
            {
                EntityManager.AddComponent<ModifiedConnections>(node);
            }

            if (!EntityManager.HasBuffer<ModifiedLaneConnections>(node))
            {
                EntityManager.AddBuffer<ModifiedLaneConnections>(node);
            }

            ClearForbiddenTurnUpgrades(node);
            AddUpdatedIfMissing(node);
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

        private void AddUpdatedIfMissing(Entity entity)
        {
            if (!EntityManager.HasComponent<Updated>(entity))
            {
                EntityManager.AddComponent<Updated>(entity);
            }
        }

        private bool TryResolveTrafficSystems()
        {
            if (World == null || !World.IsCreated)
            {
                return false;
            }

            m_ToolSystem ??= World.GetExistingSystemManaged<ToolSystem>();
            m_DefaultToolSystem ??= World.GetExistingSystemManaged<DefaultToolSystem>();
            m_TrafficUiSystem ??= World.GetExistingSystemManaged<ModUISystem>();
            m_LaneConnectorToolSystem ??= World.GetExistingSystemManaged<LaneConnectorToolSystem>();

            return m_ToolSystem != null &&
                   m_DefaultToolSystem != null &&
                   m_TrafficUiSystem != null &&
                   m_LaneConnectorToolSystem != null;
        }

        private bool TryGetTrafficEditIntersection(Entity node, out Entity editEntity)
        {
            editEntity = Entity.Null;
            if (node == Entity.Null || m_ExternalEditIntersectionQuery.IsEmptyIgnoreFilter)
            {
                return false;
            }

            using NativeArray<Entity> editEntities = m_ExternalEditIntersectionQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < editEntities.Length; i++)
            {
                Entity candidate = editEntities[i];
                if (!EntityManager.Exists(candidate) || !EntityManager.HasComponent<EditIntersection>(candidate))
                {
                    continue;
                }

                if (EntityManager.GetComponentData<EditIntersection>(candidate).node != node)
                {
                    continue;
                }

                editEntity = candidate;
                return true;
            }

            return false;
        }
    }
}

using System.Text;
using Game;
using Game.Common;
using Game.Net;
using Unity.Collections;
using Unity.Entities;

namespace Traffic_Settings
{
    internal static class TrafficSettingsDeadEndDebugState
    {
        public static string DisplayText { get; set; } = "Traffic Settings Crosswalk Debug\nLoading...";
    }

    internal partial class TrafficSettingsDeadEndDebugSystem : GameSystemBase
    {
        private const int RefreshIntervalFrames = 15;

        private EntityQuery m_NodeQuery;
        private EntityQuery m_PedestrianLaneQuery;
        private int m_RefreshCountdown;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_PedestrianLaneQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<PedestrianLane>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Game.Tools.Temp>(),
                },
            });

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
                    ComponentType.ReadOnly<Game.Tools.Temp>(),
                },
            });
        }

        protected override void OnUpdate()
        {
            if (m_RefreshCountdown > 0)
            {
                m_RefreshCountdown--;
                return;
            }

            m_RefreshCountdown = RefreshIntervalFrames;

            int crosswalkLaneCount = 0;
            int unsafeCrosswalkLaneCount = 0;
            int sideConnectionPedestrianLaneCount = 0;
            int totalNodeCount = 0;
            int nonHighwayNodeCount = 0;

            using NativeArray<Entity> nodes = m_NodeQuery.ToEntityArray(Allocator.Temp);
            totalNodeCount = nodes.Length;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (TrafficSettingsCrosswalkUtility.HasAnyNonHighwaySegment(EntityManager, nodes[i]))
                {
                    nonHighwayNodeCount++;
                }
            }

            using NativeArray<PedestrianLane> pedestrianLanes = m_PedestrianLaneQuery.ToComponentDataArray<PedestrianLane>(Allocator.Temp);
            for (int i = 0; i < pedestrianLanes.Length; i++)
            {
                PedestrianLane pedestrianLane = pedestrianLanes[i];
                if ((pedestrianLane.m_Flags & PedestrianLaneFlags.Crosswalk) != 0)
                {
                    crosswalkLaneCount++;
                    if ((pedestrianLane.m_Flags & PedestrianLaneFlags.Unsafe) != 0)
                    {
                        unsafeCrosswalkLaneCount++;
                    }
                }

                if ((pedestrianLane.m_Flags & PedestrianLaneFlags.SideConnection) != 0)
                {
                    sideConnectionPedestrianLaneCount++;
                }
            }

            StringBuilder builder = new StringBuilder(128);
            builder.AppendLine("Traffic Settings Crosswalk Debug");
            builder.Append("Total nodes: ").AppendLine(totalNodeCount.ToString());
            builder.Append("Non-highway nodes: ").AppendLine(nonHighwayNodeCount.ToString());
            builder.Append("Crosswalk lanes: ").AppendLine(crosswalkLaneCount.ToString());
            builder.Append("Unsafe crosswalk lanes: ").AppendLine(unsafeCrosswalkLaneCount.ToString());
            builder.Append("Pedestrian side lanes: ").Append(sideConnectionPedestrianLaneCount);
            TrafficSettingsDeadEndDebugState.DisplayText = builder.ToString();
        }
    }
}

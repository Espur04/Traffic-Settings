using Game.Common;
using Game.Net;
using Game.Prefabs;
using Traffic.CommonData;
using Unity.Entities;
using Unity.Mathematics;
using NetSubLane = Game.Net.SubLane;

namespace Traffic_Settings
{
    internal static class TrafficSettingsNodeSelection
    {
        private const float SelectableGeometryLengthThreshold = 0.05f;
        // Only reject nodes that are effectively perfectly straight continuations.
        // This keeps 179° V-like nodes selectable while still filtering exact segment splits.
        private const float SelectableTwoEdgeAbsDotThreshold = 0.99995f;

        public static bool MeetsBasicTrafficCompatibility(EntityManager entityManager, Entity node)
        {
            if (!entityManager.Exists(node) ||
                entityManager.HasComponent<Deleted>(node) ||
                entityManager.HasComponent<Game.Tools.Temp>(node) ||
                entityManager.HasComponent<Roundabout>(node) ||
                IsMoveableBridgeNode(entityManager, node) ||
                !entityManager.HasBuffer<ConnectedEdge>(node) ||
                !entityManager.HasBuffer<NetSubLane>(node))
            {
                return false;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = entityManager.GetBuffer<ConnectedEdge>(node);
            DynamicBuffer<NetSubLane> subLanes = entityManager.GetBuffer<NetSubLane>(node);
            return connectedEdges.Length >= 2 &&
                   !subLanes.IsEmpty &&
                   HasCompatibleEdges(entityManager, connectedEdges);
        }

        public static bool IsSelectableNode(EntityManager entityManager, Entity node)
        {
            if (!MeetsBasicTrafficCompatibility(entityManager, node))
            {
                return false;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = entityManager.GetBuffer<ConnectedEdge>(node);
            return IsTrafficSelectableLikeNode(entityManager, node, connectedEdges);
        }

        private static bool IsMoveableBridgeNode(EntityManager entityManager, Entity node)
        {
            if (!entityManager.HasComponent<TrafficLights>(node))
            {
                return false;
            }

            TrafficLights trafficLights = entityManager.GetComponentData<TrafficLights>(node);
            return (trafficLights.m_Flags & TrafficLightFlags.MoveableBridge) != 0;
        }

        private static bool HasCompatibleEdges(EntityManager entityManager, DynamicBuffer<ConnectedEdge> connectedEdges)
        {
            int compatibleEdgeCount = 0;
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (!entityManager.Exists(edgeEntity) || !entityManager.HasComponent<Composition>(edgeEntity))
                {
                    continue;
                }

                Composition composition = entityManager.GetComponentData<Composition>(edgeEntity);
                if (!entityManager.HasBuffer<NetCompositionLane>(composition.m_Edge))
                {
                    continue;
                }

                DynamicBuffer<NetCompositionLane> lanes = entityManager.GetBuffer<NetCompositionLane>(composition.m_Edge);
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

        private static bool IsTrafficSelectableLikeNode(EntityManager entityManager, Entity node, DynamicBuffer<ConnectedEdge> connectedEdges)
        {
            int compatibleEdgeCount = 0;
            int selectableGeometryCount = 0;
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                if (TryGetCompatibleSelectableEdgeData(entityManager, node, connectedEdges[i], out _, out _, out _, out bool hasSelectableGeometry))
                {
                    compatibleEdgeCount++;
                    if (hasSelectableGeometry)
                    {
                        selectableGeometryCount++;
                    }
                }
            }

            if (compatibleEdgeCount >= 3)
            {
                return selectableGeometryCount >= 2;
            }

            if (compatibleEdgeCount != 2 || selectableGeometryCount < 2)
            {
                return false;
            }

            return TryGetTwoEdgeSelectionData(entityManager, node, connectedEdges, out float2 firstDirection, out _, out int firstCompatibleLaneCount, out float2 secondDirection, out _, out int secondCompatibleLaneCount) &&
                   (firstCompatibleLaneCount != secondCompatibleLaneCount ||
                    math.abs(math.dot(firstDirection, secondDirection)) < SelectableTwoEdgeAbsDotThreshold);
        }

        private static bool TryGetCompatibleSelectableEdgeData(EntityManager entityManager, Entity node, ConnectedEdge connectedEdge, out float2 direction, out Entity prefab, out int compatibleLaneCount, out bool hasSelectableGeometry)
        {
            direction = float2.zero;
            prefab = Entity.Null;
            compatibleLaneCount = 0;
            hasSelectableGeometry = false;

            Entity edgeEntity = connectedEdge.m_Edge;
            if (!entityManager.Exists(edgeEntity) ||
                !entityManager.HasComponent<Composition>(edgeEntity) ||
                !entityManager.HasComponent<Edge>(edgeEntity) ||
                !entityManager.HasComponent<Curve>(edgeEntity))
            {
                return false;
            }

            Composition composition = entityManager.GetComponentData<Composition>(edgeEntity);
            prefab = composition.m_Edge;
            if (!entityManager.HasBuffer<NetCompositionLane>(prefab))
            {
                return false;
            }

            DynamicBuffer<NetCompositionLane> lanes = entityManager.GetBuffer<NetCompositionLane>(prefab);
            compatibleLaneCount = CountCompatibleLanes(lanes);
            if (compatibleLaneCount <= 0)
            {
                return false;
            }

            Edge edge = entityManager.GetComponentData<Edge>(edgeEntity);
            Curve curve = entityManager.GetComponentData<Curve>(edgeEntity);
            float3 tangent = edge.m_Start == node
                ? curve.m_Bezier.b - curve.m_Bezier.a
                : edge.m_End == node
                    ? curve.m_Bezier.c - curve.m_Bezier.d
                    : float3.zero;

            direction = math.normalizesafe(tangent.xz);
            if (math.lengthsq(direction) < 0.0001f)
            {
                return false;
            }

            hasSelectableGeometry = TryGetNodeEdgeGeometry(entityManager, node, edgeEntity, out EdgeNodeGeometry nodeGeometry) &&
                                    HasSelectableNodeGeometry(nodeGeometry);
            return true;
        }

        private static bool TryGetTwoEdgeSelectionData(EntityManager entityManager, Entity node, DynamicBuffer<ConnectedEdge> connectedEdges, out float2 firstDirection, out Entity firstPrefab, out int firstCompatibleLaneCount, out float2 secondDirection, out Entity secondPrefab, out int secondCompatibleLaneCount)
        {
            firstDirection = float2.zero;
            secondDirection = float2.zero;
            firstPrefab = Entity.Null;
            secondPrefab = Entity.Null;
            firstCompatibleLaneCount = 0;
            secondCompatibleLaneCount = 0;

            bool hasFirst = false;
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                if (!TryGetCompatibleSelectableEdgeData(entityManager, node, connectedEdges[i], out float2 direction, out Entity prefab, out int compatibleLaneCount, out bool hasSelectableGeometry) ||
                    !hasSelectableGeometry)
                {
                    continue;
                }

                if (!hasFirst)
                {
                    firstDirection = direction;
                    firstPrefab = prefab;
                    firstCompatibleLaneCount = compatibleLaneCount;
                    hasFirst = true;
                    continue;
                }

                secondDirection = direction;
                secondPrefab = prefab;
                secondCompatibleLaneCount = compatibleLaneCount;
                return true;
            }

            return false;
        }

        private static int CountCompatibleLanes(DynamicBuffer<NetCompositionLane> lanes)
        {
            int compatibleLaneCount = 0;
            for (int laneIndex = 0; laneIndex < lanes.Length; laneIndex++)
            {
                if ((lanes[laneIndex].m_Flags & (LaneFlags.Road | LaneFlags.Track)) != 0)
                {
                    compatibleLaneCount++;
                }
            }

            return compatibleLaneCount;
        }

        private static bool TryGetNodeEdgeGeometry(EntityManager entityManager, Entity node, Entity edgeEntity, out EdgeNodeGeometry nodeGeometry)
        {
            nodeGeometry = default;
            if (!entityManager.Exists(edgeEntity) || !entityManager.HasComponent<Edge>(edgeEntity))
            {
                return false;
            }

            Edge edge = entityManager.GetComponentData<Edge>(edgeEntity);
            if (edge.m_Start == node && entityManager.HasComponent<StartNodeGeometry>(edgeEntity))
            {
                nodeGeometry = entityManager.GetComponentData<StartNodeGeometry>(edgeEntity).m_Geometry;
                return true;
            }

            if (edge.m_End == node && entityManager.HasComponent<EndNodeGeometry>(edgeEntity))
            {
                nodeGeometry = entityManager.GetComponentData<EndNodeGeometry>(edgeEntity).m_Geometry;
                return true;
            }

            return false;
        }

        private static bool HasSelectableNodeGeometry(EdgeNodeGeometry nodeGeometry)
        {
            return nodeGeometry.m_MiddleRadius > SelectableGeometryLengthThreshold ||
                   math.any(nodeGeometry.m_Left.m_Length > SelectableGeometryLengthThreshold) ||
                   math.any(nodeGeometry.m_Right.m_Length > SelectableGeometryLengthThreshold);
        }
    }
}

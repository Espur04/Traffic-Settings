using Game.Net;
using Game.Prefabs;
using Unity.Entities;

namespace Traffic_Settings
{
    internal static class TrafficSettingsCrosswalkUtility
    {
        public static bool HasAnyNonHighwaySegment(EntityManager entityManager, Entity node)
        {
            if (!entityManager.Exists(node) || !entityManager.HasBuffer<ConnectedEdge>(node))
            {
                return false;
            }

            DynamicBuffer<ConnectedEdge> connectedEdges = entityManager.GetBuffer<ConnectedEdge>(node);
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edgeEntity = connectedEdges[i].m_Edge;
                if (IsNonHighwayRoadEdge(entityManager, edgeEntity))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsNonHighwayRoadEdge(EntityManager entityManager, Entity edgeEntity)
        {
            if (!entityManager.Exists(edgeEntity) || !entityManager.HasComponent<Composition>(edgeEntity))
            {
                return false;
            }

            Composition composition = entityManager.GetComponentData<Composition>(edgeEntity);
            Entity edgePrefab = composition.m_Edge;
            if (edgePrefab == Entity.Null || !entityManager.Exists(edgePrefab))
            {
                return false;
            }

            if (entityManager.HasComponent<RoadComposition>(edgePrefab))
            {
                RoadComposition roadComposition = entityManager.GetComponentData<RoadComposition>(edgePrefab);
                return (roadComposition.m_Flags & Game.Prefabs.RoadFlags.UseHighwayRules) == 0;
            }

            if (entityManager.HasComponent<RoadData>(edgePrefab))
            {
                RoadData roadData = entityManager.GetComponentData<RoadData>(edgePrefab);
                return (roadData.m_Flags & Game.Prefabs.RoadFlags.UseHighwayRules) == 0;
            }

            return false;
        }

        public static bool TryGetVisualState(EntityManager entityManager, Entity node, Entity edgeEntity, out Entity nodeComposition, out bool isStartSide, out Entity otherNode, out bool supportsCrosswalks, out bool defaultVisualEnabled, out bool effectiveVisualEnabled, out bool hasAddOverride, out bool hasRemoveOverride)
        {
            nodeComposition = Entity.Null;
            isStartSide = false;
            otherNode = Entity.Null;
            supportsCrosswalks = false;
            defaultVisualEnabled = false;
            effectiveVisualEnabled = false;
            hasAddOverride = false;
            hasRemoveOverride = false;

            if (!TryGetNodeCompositionEntity(entityManager, node, edgeEntity, out Entity currentNodeComposition, out isStartSide, out otherNode))
            {
                return false;
            }

            nodeComposition = ResolveBaseNodeComposition(entityManager, currentNodeComposition);
            if (!entityManager.Exists(nodeComposition) || !entityManager.HasComponent<NetCompositionData>(nodeComposition))
            {
                return false;
            }

            supportsCrosswalks = SupportsCrosswalks(entityManager, nodeComposition);
            if (!supportsCrosswalks)
            {
                return false;
            }

            defaultVisualEnabled = (entityManager.GetComponentData<NetCompositionData>(nodeComposition).m_Flags.m_General & CompositionFlags.General.Crosswalk) != 0;
            CompositionFlags.Side sideFlags = GetNodeSideFlags(entityManager, edgeEntity, isStartSide);
            hasAddOverride = (sideFlags & CompositionFlags.Side.AddCrosswalk) != 0;
            hasRemoveOverride = (sideFlags & CompositionFlags.Side.RemoveCrosswalk) != 0;
            effectiveVisualEnabled = hasRemoveOverride
                ? false
                : hasAddOverride
                    ? true
                    : defaultVisualEnabled;
            return true;
        }

        public static bool SetVisualOverride(EntityManager entityManager, Entity node, Entity edgeEntity, bool enable, out Entity otherNode)
        {
            otherNode = Entity.Null;
            if (!TryGetNodeCompositionEntity(entityManager, node, edgeEntity, out Entity currentNodeComposition, out bool isStartSide, out otherNode))
            {
                return false;
            }

            bool changed = false;
            Entity baseNodeComposition = ResolveBaseNodeComposition(entityManager, currentNodeComposition);
            if (baseNodeComposition != currentNodeComposition &&
                entityManager.Exists(edgeEntity) &&
                entityManager.HasComponent<Composition>(edgeEntity))
            {
                Composition composition = entityManager.GetComponentData<Composition>(edgeEntity);
                if (isStartSide && composition.m_StartNode != baseNodeComposition)
                {
                    composition.m_StartNode = baseNodeComposition;
                    entityManager.SetComponentData(edgeEntity, composition);
                    changed = true;
                }
                else if (!isStartSide && composition.m_EndNode != baseNodeComposition)
                {
                    composition.m_EndNode = baseNodeComposition;
                    entityManager.SetComponentData(edgeEntity, composition);
                    changed = true;
                }
            }

            if (!entityManager.Exists(baseNodeComposition) ||
                !entityManager.HasComponent<NetCompositionData>(baseNodeComposition) ||
                !SupportsCrosswalks(entityManager, baseNodeComposition))
            {
                return changed;
            }

            bool defaultVisualEnabled = (entityManager.GetComponentData<NetCompositionData>(baseNodeComposition).m_Flags.m_General & CompositionFlags.General.Crosswalk) != 0;
            bool hasUpgraded = entityManager.HasComponent<Upgraded>(edgeEntity);
            CompositionFlags flags = hasUpgraded
                ? entityManager.GetComponentData<Upgraded>(edgeEntity).m_Flags
                : default;

            CompositionFlags.Side sideFlags = isStartSide ? flags.m_Left : flags.m_Right;
            CompositionFlags.Side updatedSideFlags = sideFlags & ~(CompositionFlags.Side.AddCrosswalk | CompositionFlags.Side.RemoveCrosswalk);
            if (enable)
            {
                if (!defaultVisualEnabled)
                {
                    updatedSideFlags |= CompositionFlags.Side.AddCrosswalk;
                }
            }
            else if (defaultVisualEnabled)
            {
                updatedSideFlags |= CompositionFlags.Side.RemoveCrosswalk;
            }

            if (updatedSideFlags == sideFlags)
            {
                return changed;
            }

            if (isStartSide)
            {
                flags.m_Left = updatedSideFlags;
            }
            else
            {
                flags.m_Right = updatedSideFlags;
            }

            if (flags.Equals(default(CompositionFlags)))
            {
                if (hasUpgraded)
                {
                    entityManager.RemoveComponent<Upgraded>(edgeEntity);
                }
            }
            else if (hasUpgraded)
            {
                entityManager.SetComponentData(edgeEntity, new Upgraded { m_Flags = flags });
            }
            else
            {
                entityManager.AddComponentData(edgeEntity, new Upgraded { m_Flags = flags });
            }

            return true;
        }

        public static bool TryGetNodeCompositionEntity(EntityManager entityManager, Entity node, Entity edgeEntity, out Entity nodeComposition, out bool isStartSide, out Entity otherNode)
        {
            nodeComposition = Entity.Null;
            isStartSide = false;
            otherNode = Entity.Null;
            if (!entityManager.Exists(edgeEntity) ||
                !entityManager.HasComponent<Edge>(edgeEntity) ||
                !entityManager.HasComponent<Composition>(edgeEntity))
            {
                return false;
            }

            Edge edge = entityManager.GetComponentData<Edge>(edgeEntity);
            Composition composition = entityManager.GetComponentData<Composition>(edgeEntity);
            if (edge.m_Start == node)
            {
                nodeComposition = composition.m_StartNode;
                isStartSide = true;
                otherNode = edge.m_End;
                return nodeComposition != Entity.Null;
            }

            if (edge.m_End == node)
            {
                nodeComposition = composition.m_EndNode;
                otherNode = edge.m_Start;
                return nodeComposition != Entity.Null;
            }

            return false;
        }

        public static Entity ResolveBaseNodeComposition(EntityManager entityManager, Entity nodeComposition)
        {
            if (!entityManager.Exists(nodeComposition))
            {
                return nodeComposition;
            }

            if (entityManager.HasComponent<Prefab>(nodeComposition))
            {
                return nodeComposition;
            }

            if (entityManager.HasComponent<PrefabRef>(nodeComposition))
            {
                Entity prefab = entityManager.GetComponentData<PrefabRef>(nodeComposition).m_Prefab;
                if (prefab != Entity.Null &&
                    entityManager.Exists(prefab) &&
                    entityManager.HasComponent<NetCompositionData>(prefab))
                {
                    return prefab;
                }
            }

            return nodeComposition;
        }

        public static bool SupportsCrosswalks(EntityManager entityManager, Entity nodeComposition)
        {
            return entityManager.Exists(nodeComposition) &&
                   entityManager.HasComponent<NetCompositionData>(nodeComposition) &&
                   entityManager.HasBuffer<NetCompositionCrosswalk>(nodeComposition) &&
                   entityManager.GetBuffer<NetCompositionCrosswalk>(nodeComposition).Length > 0;
        }

        private static CompositionFlags.Side GetNodeSideFlags(EntityManager entityManager, Entity edgeEntity, bool isStartSide)
        {
            if (!entityManager.Exists(edgeEntity) || !entityManager.HasComponent<Upgraded>(edgeEntity))
            {
                return default;
            }

            CompositionFlags flags = entityManager.GetComponentData<Upgraded>(edgeEntity).m_Flags;
            return isStartSide ? flags.m_Left : flags.m_Right;
        }
    }
}

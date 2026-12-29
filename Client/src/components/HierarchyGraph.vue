<script setup>
import { computed } from 'vue'

const NODE_WIDTH = 190
const NODE_HEIGHT = 56
const COLUMN_GAP = 90
const ROW_GAP = 22
const PADDING = 30

const props = defineProps({
  nodes: {
    type: Array,
    default: () => [],
  },
  edges: {
    type: Array,
    default: () => [],
  },
})

const layout = computed(() => {
  const byLevel = new Map()
  for (const node of props.nodes) {
    if (!byLevel.has(node.level)) byLevel.set(node.level, [])
    byLevel.get(node.level).push(node)
  }

  const positions = new Map()
  let maxNodes = 0
  let maxLevel = 0
  for (const [level, levelNodes] of [...byLevel.entries()].sort((a, b) => a[0] - b[0])) {
    levelNodes.sort((a, b) => a.subdivisionName.localeCompare(b.subdivisionName, 'ru'))
    maxLevel = Math.max(maxLevel, level)
    maxNodes = Math.max(maxNodes, levelNodes.length)
    levelNodes.forEach((node, index) => {
      positions.set(node.subdivisionId, {
        x: PADDING + level * (NODE_WIDTH + COLUMN_GAP),
        y: PADDING + index * (NODE_HEIGHT + ROW_GAP),
      })
    })
  }

  const width = Math.max(
    520,
    PADDING * 2 + (maxLevel + 1) * NODE_WIDTH + maxLevel * COLUMN_GAP,
  )
  const height = Math.max(
    220,
    PADDING * 2 + maxNodes * NODE_HEIGHT + Math.max(0, maxNodes - 1) * ROW_GAP,
  )
  const positionedNodes = props.nodes.map((node) => ({
    ...node,
    ...positions.get(node.subdivisionId),
  }))
  const paths = props.edges
    .map((edge) => {
      const from = positions.get(edge.parentSubdivisionId)
      const to = positions.get(edge.childSubdivisionId)
      if (!from || !to) return null
      const startX = from.x + NODE_WIDTH
      const startY = from.y + NODE_HEIGHT / 2
      const endX = to.x
      const endY = to.y + NODE_HEIGHT / 2
      const bend = Math.max(40, (endX - startX) / 2)
      return {
        key: `${edge.parentSubdivisionId}-${edge.childSubdivisionId}`,
        path: `M ${startX} ${startY} C ${startX + bend} ${startY}, ${endX - bend} ${endY}, ${endX} ${endY}`,
      }
    })
    .filter(Boolean)

  return { width, height, nodes: positionedNodes, paths }
})
</script>

<template>
  <div v-if="nodes.length" class="graph-scroll">
    <svg
      class="hierarchy-graph"
      :width="layout.width"
      :height="layout.height"
      :viewBox="`0 0 ${layout.width} ${layout.height}`"
      role="img"
      aria-label="Граф распределения расходов между подразделениями"
    >
      <defs>
        <marker
          id="hierarchy-arrow"
          viewBox="0 0 10 10"
          refX="9"
          refY="5"
          markerWidth="7"
          markerHeight="7"
          orient="auto-start-reverse"
        >
          <path d="M 0 0 L 10 5 L 0 10 z" />
        </marker>
      </defs>

      <path
        v-for="edge in layout.paths"
        :key="edge.key"
        class="edge"
        :d="edge.path"
        marker-end="url(#hierarchy-arrow)"
      />

      <g v-for="node in layout.nodes" :key="node.subdivisionId">
        <rect
          class="node-box"
          :x="node.x"
          :y="node.y"
          :width="NODE_WIDTH"
          :height="NODE_HEIGHT"
          rx="9"
        />
        <foreignObject
          :x="node.x + 10"
          :y="node.y + 6"
          :width="NODE_WIDTH - 20"
          :height="NODE_HEIGHT - 12"
        >
          <div xmlns="http://www.w3.org/1999/xhtml" class="node-content">
            <strong :title="node.subdivisionName">{{ node.subdivisionName }}</strong>
            <span>Уровень {{ node.level }}</span>
          </div>
        </foreignObject>
      </g>
    </svg>
  </div>
  <p v-else class="muted graph-empty">
    В регистре распределения расходов нет связей для этого месяца.
  </p>
</template>

<style scoped>
.graph-scroll {
  overflow: auto;
  border: 1px solid var(--border);
  border-radius: 9px;
  background: #f8fafc;
}

.hierarchy-graph {
  display: block;
  min-width: 100%;
}

.edge {
  fill: none;
  stroke: #64748b;
  stroke-width: 2;
}

#hierarchy-arrow path {
  fill: #64748b;
}

.node-box {
  fill: #ffffff;
  stroke: #93c5fd;
  stroke-width: 1.5;
}

.node-content {
  display: flex;
  width: 100%;
  height: 100%;
  flex-direction: column;
  justify-content: center;
  gap: 3px;
  overflow: hidden;
  color: #0f172a;
}

.node-content strong {
  overflow: hidden;
  font-size: 0.82rem;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.node-content span {
  color: var(--muted);
  font-size: 0.7rem;
}

.graph-empty {
  margin: 0;
}
</style>

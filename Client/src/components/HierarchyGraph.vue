<script setup>
import { shallowRef, watch } from 'vue'
import dagre from '@dagrejs/dagre'
import {
  Background,
  Controls,
  Handle,
  MarkerType,
  MiniMap,
  Panel,
  Position,
  VueFlow,
} from '@xyflow/vue'
import '@xyflow/vue/style.css'

const NODE_WIDTH = 190
const NODE_HEIGHT = 64
const LEVEL_COLORS = [
  { border: '#2563eb', background: '#eff6ff', text: '#1e3a8a' },
  { border: '#059669', background: '#ecfdf5', text: '#065f46' },
  { border: '#d97706', background: '#fffbeb', text: '#92400e' },
  { border: '#7c3aed', background: '#f5f3ff', text: '#4c1d95' },
  { border: '#e11d48', background: '#fff1f2', text: '#881337' },
  { border: '#0891b2', background: '#ecfeff', text: '#155e75' },
  { border: '#ea580c', background: '#fff7ed', text: '#9a3412' },
  { border: '#65a30d', background: '#f7fee7', text: '#3f6212' },
  { border: '#475569', background: '#f8fafc', text: '#1e293b' },
  { border: '#c026d3', background: '#fdf4ff', text: '#701a75' },
]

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

const flowNodes = shallowRef([])
const flowEdges = shallowRef([])

function handleTop(index, count) {
  if (count <= 1) return '50%'
  const start = 16
  const end = 84
  return `${start + ((end - start) * index) / (count - 1)}%`
}

function colorForLevel(level) {
  if (LEVEL_COLORS[level]) return LEVEL_COLORS[level]
  const hue = (210 + level * 137.508) % 360
  return {
    border: `hsl(${hue} 65% 45%)`,
    background: `hsl(${hue} 80% 96%)`,
    text: `hsl(${hue} 55% 25%)`,
  }
}

function miniMapNodeColor(node) {
  return node.data?.color?.background ?? '#ffffff'
}

function layoutGraph() {
  if (!props.nodes.length) {
    flowNodes.value = []
    flowEdges.value = []
    return
  }

  const graph = new dagre.graphlib.Graph().setDefaultEdgeLabel(() => ({}))
  graph.setGraph({
    rankdir: 'LR',
    nodesep: 28,
    ranksep: 90,
    ranker: 'network-simplex',
  })

  for (const node of props.nodes) {
    graph.setNode(String(node.subdivisionId), {
      width: NODE_WIDTH,
      height: NODE_HEIGHT,
    })
  }
  const parentsByNode = new Map()
  const childrenByNode = new Map()
  for (const edge of props.edges) {
    const parentId = String(edge.parentSubdivisionId)
    const childId = String(edge.childSubdivisionId)
    if (!parentsByNode.has(childId)) parentsByNode.set(childId, new Set())
    if (!childrenByNode.has(parentId)) childrenByNode.set(parentId, new Set())
    parentsByNode.get(childId).add(parentId)
    childrenByNode.get(parentId).add(childId)
    graph.setEdge(
      parentId,
      childId,
    )
  }
  dagre.layout(graph)

  const colorsById = new Map()
  flowNodes.value = props.nodes.map((node) => {
    const nodeId = String(node.subdivisionId)
    const position = graph.node(nodeId)
    const parentIds = [...(parentsByNode.get(nodeId) ?? [])].sort()
    const childIds = [...(childrenByNode.get(nodeId) ?? [])].sort()
    const color = colorForLevel(node.level)
    colorsById.set(nodeId, color)
    return {
      id: nodeId,
      type: 'subdivision',
      position: {
        x: position.x - NODE_WIDTH / 2,
        y: position.y - NODE_HEIGHT / 2,
      },
      data: {
        label: node.subdivisionName,
        level: node.level,
        color,
        inputHandles: parentIds.map((parentId, index) => ({
          id: `in-${parentId}`,
          top: handleTop(index, parentIds.length),
        })),
        outputHandles: childIds.map((childId, index) => ({
          id: `out-${childId}`,
          top: handleTop(index, childIds.length),
        })),
      },
      draggable: true,
      selectable: false,
      color: color.border,
    }
  })
  flowEdges.value = props.edges.map((edge) => {
    const sourceId = String(edge.parentSubdivisionId)
    const sourceColor = colorsById.get(sourceId)?.border ?? '#64748b'
    return {
      id: `${edge.parentSubdivisionId}-${edge.childSubdivisionId}`,
      source: sourceId,
      target: String(edge.childSubdivisionId),
      sourceHandle: `out-${edge.childSubdivisionId}`,
      targetHandle: `in-${edge.parentSubdivisionId}`,
      type: 'default',
      style: { stroke: sourceColor },
      markerEnd: {
        type: MarkerType.ArrowClosed,
        color: sourceColor,
      },
      selectable: false,
      deletable: false,
    }
  })
}

watch(() => [props.nodes, props.edges], layoutGraph, { immediate: true })
</script>

<template>
  <div v-if="nodes.length" class="graph-canvas">
    <VueFlow
      v-model:nodes="flowNodes"
      v-model:edges="flowEdges"
      :min-zoom="0.2"
      :max-zoom="2"
      :nodes-draggable="true"
      :nodes-connectable="false"
      :elements-selectable="false"
      :edges-focusable="false"
      fit-view
    >
      <Background pattern-color="#cbd5e1" :gap="20" :size="1.5" />
      <Controls position="bottom-left" />
      <MiniMap
        position="bottom-right"
        pannable
        zoomable
        :node-color="miniMapNodeColor"
        mask-color="rgba(248, 250, 252, 0.72)"
      />
      <Panel position="top-right">
        <button
          class="icon-button"
          type="button"
          title="Выровнять автоматически"
          aria-label="Выровнять автоматически"
          @click="layoutGraph"
        >
          <i class="fi fi-rr-refresh" aria-hidden="true"></i>
        </button>
      </Panel>

      <template #node-subdivision="{ data }">
        <div
          class="subdivision-node"
          :title="data.label"
          :style="{
            borderColor: data.color.border,
            backgroundColor: data.color.background,
            color: data.color.text,
          }"
        >
          <strong>{{ data.label }}</strong>
          <span>Уровень {{ data.level }}</span>
        </div>
        <Handle
          v-for="handle in data.inputHandles"
          :id="handle.id"
          :key="handle.id"
          type="target"
          :position="Position.Left"
          :connectable="false"
          :style="{ top: handle.top }"
        />
        <Handle
          v-for="handle in data.outputHandles"
          :id="handle.id"
          :key="handle.id"
          type="source"
          :position="Position.Right"
          :connectable="false"
          :style="{ top: handle.top }"
        />
      </template>
    </VueFlow>
  </div>
  <p v-else class="muted graph-empty">
    В регистре распределения расходов нет связей для этого месяца.
  </p>
</template>

<style scoped>
.graph-canvas {
  height: min(520px, calc(100vh - 230px));
  min-height: 300px;
  overflow: hidden;
  border: 1px solid var(--border);
  border-radius: 9px;
  background: #f8fafc;
}

.graph-canvas :deep(.vue-flow__pane) {
  cursor: grab;
}

.graph-canvas :deep(.vue-flow__pane.dragging) {
  cursor: grabbing;
}

.graph-canvas :deep(.vue-flow__node-subdivision) {
  padding: 0;
  border: 0;
  background: transparent;
  box-shadow: none;
}

.graph-canvas :deep(.vue-flow__node-subdivision:hover) {
  box-shadow: none;
}

.graph-canvas :deep(.vue-flow__handle) {
  width: 1px;
  height: 1px;
  min-width: 0;
  min-height: 0;
  border: 0;
  opacity: 0;
  pointer-events: none;
}

.graph-canvas :deep(.vue-flow__edge-path) {
  stroke: #64748b;
  stroke-width: 2;
}

.subdivision-node {
  display: flex;
  width: 190px;
  height: 64px;
  box-sizing: border-box;
  flex-direction: column;
  justify-content: center;
  gap: 4px;
  padding: 8px 12px;
  overflow: hidden;
  border: 1.5px solid #93c5fd;
  border-radius: 9px;
  background: #ffffff;
  color: #0f172a;
  cursor: move;
  user-select: none;
}

.subdivision-node strong {
  overflow: hidden;
  font-size: 0.82rem;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.subdivision-node span {
  color: inherit;
  font-size: 0.7rem;
  opacity: 0.72;
}

.graph-empty {
  margin: 0;
}
</style>

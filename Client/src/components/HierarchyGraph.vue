<script setup>
import { computed, ref, shallowRef, watch } from 'vue'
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

const NODE_WIDTH = 250
const NODE_HEIGHT = 118
const MIN_EDGE_WIDTH = 1.75
const MAX_EDGE_WIDTH = 8
const amountFormatter = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})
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
const selectedNode = ref(null)
const showDetails = ref(false)
const incomingTransferGroups = computed(() =>
  groupTransfers(selectedNode.value?.indirectCalculation?.incomingTransfers),
)
const outgoingTransferGroups = computed(() =>
  groupTransfers(selectedNode.value?.indirectCalculation?.outgoingTransfers),
)

function groupTransfers(transfers) {
  if (!Array.isArray(transfers) || !transfers.length) return []
  const groups = new Map()
  for (const transfer of transfers) {
    const groupKey = String(transfer.relatedSubdivisionId)
    if (!groups.has(groupKey)) {
      groups.set(groupKey, {
        subdivisionId: transfer.relatedSubdivisionId,
        subdivisionName:
          transfer.relatedSubdivisionName
          || `Подразделение №${transfer.relatedSubdivisionId}`,
        totalAmount: 0,
        articles: new Map(),
      })
    }
    const group = groups.get(groupKey)
    const amount = Number(transfer.amount) || 0
    group.totalAmount += amount
    const articleKey = String(transfer.articleId)
    if (!group.articles.has(articleKey)) {
      group.articles.set(articleKey, {
        articleId: transfer.articleId,
        articleName: transfer.articleName || 'Статья',
        amount: 0,
      })
    }
    group.articles.get(articleKey).amount += amount
  }

  return [...groups.values()]
    .map((group) => ({
      ...group,
      articles: [...group.articles.values()].sort(
        (left, right) =>
          right.amount - left.amount
          || left.articleName.localeCompare(right.articleName, 'ru'),
      ),
    }))
    .sort(
      (left, right) =>
        right.totalAmount - left.totalAmount
        || left.subdivisionName.localeCompare(right.subdivisionName, 'ru'),
    )
}

function openDetails(node) {
  selectedNode.value = node
  showDetails.value = true
}

function closeDetails() {
  showDetails.value = false
  selectedNode.value = null
}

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

function formatAmount(value) {
  return amountFormatter.format(Number(value || 0))
}

function transferStrokeWidth(amount, maximum) {
  if (amount <= 0 || maximum <= 0) return MIN_EDGE_WIDTH
  const ratio = Math.min(1, amount / maximum)
  const normalized = Math.sqrt(ratio)
  return MIN_EDGE_WIDTH + (MAX_EDGE_WIDTH - MIN_EDGE_WIDTH) * normalized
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
  const maximumTransferAmount = Math.max(
    0,
    ...props.edges.map((edge) => Number(edge.transferAmount) || 0),
  )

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
    const transferAmount = Number(edge.transferAmount) || 0
    if (!parentsByNode.has(childId)) parentsByNode.set(childId, new Set())
    if (!childrenByNode.has(parentId)) childrenByNode.set(parentId, new Set())
    parentsByNode.get(childId).add(parentId)
    childrenByNode.get(parentId).add(childId)
    graph.setEdge(
      parentId,
      childId,
      {
        label: transferAmount > 0 ? formatAmount(transferAmount) : '',
        width: transferAmount > 0 ? 96 : 0,
        height: transferAmount > 0 ? 22 : 0,
      },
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
        details: node,
        label: node.subdivisionName,
        level: node.level,
        incomeTotal: formatAmount(node.incomeTotal),
        expenseTotal: formatAmount(node.expenseTotal),
        ownExpenseTotal: formatAmount(node.ownExpenseTotal),
        indirectExpenseTotal: formatAmount(node.indirectExpenseTotal),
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
    const transferAmount = Number(edge.transferAmount) || 0
    const hasTransfer = transferAmount > 0
    const strokeWidth = transferStrokeWidth(
      transferAmount,
      maximumTransferAmount,
    )
    return {
      id: `${edge.parentSubdivisionId}-${edge.childSubdivisionId}`,
      source: sourceId,
      target: String(edge.childSubdivisionId),
      sourceHandle: `out-${edge.childSubdivisionId}`,
      targetHandle: `in-${edge.parentSubdivisionId}`,
      type: 'default',
      label: hasTransfer ? formatAmount(transferAmount) : '',
      labelShowBg: hasTransfer,
      labelBgPadding: [5, 2],
      labelBgBorderRadius: 999,
      labelBgStyle: {
        fill: '#ffffff',
        stroke: sourceColor,
        strokeWidth: 1,
      },
      labelStyle: {
        fill: sourceColor,
        fontSize: '11px',
        fontWeight: 700,
      },
      style: { stroke: sourceColor, strokeWidth },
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
          <div class="node-header">
            <strong>{{ data.label }}</strong>
            <div class="node-header-actions">
              <span class="node-level">Уровень {{ data.level }}</span>
              <button
                class="node-details-button nodrag nopan"
                type="button"
                title="Подробные данные подразделения"
                aria-label="Подробные данные подразделения"
                aria-haspopup="dialog"
                @pointerdown.stop
                @mousedown.stop
                @click.stop="openDetails(data.details)"
              >
                <i class="fi fi-rr-info" aria-hidden="true"></i>
              </button>
            </div>
          </div>
          <div class="node-stats">
            <div class="node-stat">
              <span>Доходы</span>
              <b>{{ data.incomeTotal }}</b>
            </div>
            <div class="node-stat">
              <span>Расходы</span>
              <b>{{ data.expenseTotal }}</b>
            </div>
            <div class="node-stat secondary">
              <span>собственные</span>
              <b>{{ data.ownExpenseTotal }}</b>
            </div>
            <div class="node-stat secondary">
              <span>косвенные</span>
              <b>{{ data.indirectExpenseTotal }}</b>
            </div>
          </div>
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

  <Teleport to="body">
    <div
      v-if="showDetails && selectedNode"
      class="node-details-backdrop"
      @click.self="closeDetails"
    >
      <section
        class="card node-details-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="node-details-title"
      >
        <div class="node-details-header">
          <div>
            <h2 id="node-details-title">{{ selectedNode.subdivisionName }}</h2>
            <p class="muted node-details-subtitle">
              Уровень {{ selectedNode.level }} · подробные итоги расчёта
            </p>
          </div>
          <button
            class="icon-button modal-close node-details-close"
            type="button"
            title="Закрыть"
            aria-label="Закрыть"
            @click="closeDetails"
          >
            <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
          </button>
        </div>

        <div class="details-summary-grid">
          <div>
            <span>Доходы</span>
            <strong>{{ formatAmount(selectedNode.incomeTotal) }}</strong>
          </div>
          <div class="summary-expense-group">
            <span>Расходы всего</span>
            <strong class="summary-expense-total">
              {{ formatAmount(selectedNode.expenseTotal) }}
            </strong>
            <div class="expense-breakdown">
              <div>
                <span>Собственные</span>
                <b>{{ formatAmount(selectedNode.ownExpenseTotal) }}</b>
              </div>
              <div>
                <span>Косвенные</span>
                <b>{{ formatAmount(selectedNode.indirectExpenseTotal) }}</b>
              </div>
            </div>
          </div>
          <div
            class="financial-result"
            :class="selectedNode.indirectCalculation.financialResult >= 0 ? 'positive' : 'negative'"
          >
            <span>Финансовый результат</span>
            <strong>{{ formatAmount(selectedNode.indirectCalculation.financialResult) }}</strong>
          </div>
        </div>

        <section class="details-section">
          <h3>Доходы по статьям</h3>
          <table v-if="selectedNode.incomeArticles?.length" class="details-table">
            <thead>
              <tr>
                <th>Статья</th>
                <th class="numeric">Сумма</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="article in selectedNode.incomeArticles"
                :key="article.articleId"
              >
                <td>{{ article.articleName }}</td>
                <td class="numeric">{{ formatAmount(article.totalAmount) }}</td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">Доходов по статьям нет.</p>
        </section>

        <section class="details-section">
          <h3>Расходы по статьям</h3>
          <table v-if="selectedNode.expenseArticles?.length" class="details-table">
            <thead>
              <tr>
                <th>Статья</th>
                <th class="numeric">Собственные</th>
                <th class="numeric">Косвенные</th>
                <th class="numeric">Итого</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="article in selectedNode.expenseArticles"
                :key="article.articleId"
              >
                <td>{{ article.articleName }}</td>
                <td class="numeric">{{ formatAmount(article.ownAmount) }}</td>
                <td class="numeric">{{ formatAmount(article.indirectAmount) }}</td>
                <td class="numeric">{{ formatAmount(article.totalAmount) }}</td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">Расходов по статьям нет.</p>
        </section>

        <section class="details-section">
          <h3>Расшифровка косвенных расходов</h3>
          <div class="indirect-summary">
            <div>
              <span>Доходы</span>
              <strong>{{ formatAmount(selectedNode.indirectCalculation.incomeTotal) }}</strong>
            </div>
            <div>
              <span>Собственные расходы</span>
              <strong>{{ formatAmount(selectedNode.indirectCalculation.ownExpenseTotal) }}</strong>
            </div>
            <div>
              <span>Входящие косвенные</span>
              <strong>{{ formatAmount(selectedNode.indirectCalculation.incomingIndirectTotal) }}</strong>
            </div>
            <div>
              <span>Доступно к распределению</span>
              <strong>{{ formatAmount(selectedNode.indirectCalculation.availableExpenseTotal) }}</strong>
            </div>
            <div class="emphasis">
              <span>Непокрытые расходы</span>
              <strong>{{ formatAmount(selectedNode.indirectCalculation.uncoveredAmount) }}</strong>
            </div>
            <div class="emphasis">
              <span>Сторнировано и распределено</span>
              <strong>{{ formatAmount(selectedNode.indirectCalculation.reversalAmount) }}</strong>
            </div>
          </div>
          <p class="muted calculation-note">
            Непокрытые расходы = max(0, собственные расходы + входящие косвенные − доходы).<br />
            Финансовый результат = доходы − общие расходы, включая косвенные.
          </p>

          <div class="transfer-block">
            <h4>Получено от других подразделений</h4>
            <div v-if="incomingTransferGroups.length" class="transfer-groups">
              <details
                v-for="group in incomingTransferGroups"
                :key="group.subdivisionId"
                class="transfer-group"
              >
                <summary>
                  <span class="transfer-group-name">{{ group.subdivisionName }}</span>
                  <span class="transfer-group-total">
                    {{ group.articles.length }} ст. · {{ formatAmount(group.totalAmount) }}
                  </span>
                  <i class="fi fi-rr-angle-small-right transfer-group-chevron" aria-hidden="true"></i>
                </summary>
                <table class="details-table transfer-group-table">
                  <thead>
                    <tr>
                      <th>Статья</th>
                      <th class="numeric">Сумма</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr
                      v-for="article in group.articles"
                      :key="article.articleId"
                    >
                      <td>{{ article.articleName }}</td>
                      <td class="numeric">{{ formatAmount(article.amount) }}</td>
                    </tr>
                  </tbody>
                </table>
              </details>
            </div>
            <p v-else class="muted">Входящих косвенных переносов нет.</p>
          </div>

          <div class="transfer-block">
            <h4>Передано другим подразделениям</h4>
            <div v-if="outgoingTransferGroups.length" class="transfer-groups">
              <details
                v-for="group in outgoingTransferGroups"
                :key="group.subdivisionId"
                class="transfer-group"
              >
                <summary>
                  <span class="transfer-group-name">{{ group.subdivisionName }}</span>
                  <span class="transfer-group-total">
                    {{ group.articles.length }} ст. · {{ formatAmount(group.totalAmount) }}
                  </span>
                  <i class="fi fi-rr-angle-small-right transfer-group-chevron" aria-hidden="true"></i>
                </summary>
                <table class="details-table transfer-group-table">
                  <thead>
                    <tr>
                      <th>Статья</th>
                      <th class="numeric">Сумма</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr
                      v-for="article in group.articles"
                      :key="article.articleId"
                    >
                      <td>{{ article.articleName }}</td>
                      <td class="numeric">{{ formatAmount(article.amount) }}</td>
                    </tr>
                  </tbody>
                </table>
              </details>
            </div>
            <p v-else class="muted">Исходящих косвенных переносов нет.</p>
          </div>
        </section>
      </section>
    </div>
  </Teleport>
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
}

.subdivision-node {
  display: flex;
  width: 250px;
  height: 118px;
  box-sizing: border-box;
  flex-direction: column;
  justify-content: flex-start;
  gap: 7px;
  padding: 8px 10px;
  overflow: hidden;
  border: 1.5px solid #93c5fd;
  border-radius: 9px;
  background: #ffffff;
  color: #0f172a;
  cursor: move;
  user-select: none;
}

.node-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  min-width: 0;
}

.node-header strong {
  min-width: 0;
  overflow: hidden;
  font-size: 0.82rem;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.node-header-actions {
  display: inline-flex;
  align-items: center;
  flex: 0 0 auto;
  gap: 5px;
}

.node-details-button {
  display: inline-flex;
  width: 22px;
  height: 22px;
  align-items: center;
  justify-content: center;
  padding: 0;
  border: 1px solid #94a3b8;
  border-radius: 5px;
  background: rgba(255, 255, 255, 0.8);
  color: #334155;
  cursor: pointer;
}

.node-details-button:hover {
  background: #ffffff;
  color: #1d4ed8;
}

.node-details-button i {
  font-size: 14px;
  line-height: 1;
}

.node-level {
  flex: 0 0 auto;
  color: inherit;
  font-size: 0.63rem;
  opacity: 0.72;
  white-space: nowrap;
}

.node-stats {
  display: grid;
  gap: 2px;
  font-variant-numeric: tabular-nums;
}

.node-stat {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 8px;
  font-size: 0.67rem;
  line-height: 1.25;
}

.node-stat span {
  opacity: 0.76;
}

.node-stat b {
  font-weight: 650;
  white-space: nowrap;
}

.node-stat.secondary {
  padding-left: 7px;
  font-size: 0.63rem;
}

.node-details-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1100;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  background: rgba(15, 23, 42, 0.5);
}

.node-details-modal {
  width: min(980px, 100%);
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.node-details-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 16px;
}

.node-details-header h2 {
  margin: 0;
  font-size: 1.15rem;
}

.node-details-subtitle {
  margin: 4px 0 0;
  font-size: 0.82rem;
}

.details-summary-grid,
.indirect-summary {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
}

.details-summary-grid {
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
}

.details-summary-grid > div,
.indirect-summary > div {
  display: flex;
  flex-direction: column;
  gap: 4px;
  padding: 10px 12px;
  border: 1px solid var(--border);
  border-radius: 7px;
  background: #f8fafc;
}

.details-summary-grid span,
.indirect-summary span {
  color: var(--muted);
  font-size: 0.72rem;
}

.details-summary-grid strong,
.indirect-summary strong {
  font-size: 0.88rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.summary-expense-group {
  background: #fff7ed !important;
  border-color: #fdba74 !important;
}

.details-summary-grid .summary-expense-total {
  font-size: 1.05rem;
  color: #9a3412;
}

.expense-breakdown {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  margin-top: 4px;
  padding-top: 7px;
  border-top: 1px solid #fed7aa;
}

.expense-breakdown > div {
  display: flex;
  flex-direction: column;
  gap: 2px;
  padding: 0;
  border: 0;
  background: transparent;
}

.expense-breakdown span {
  font-size: 0.67rem;
}

.expense-breakdown b {
  font-size: 0.76rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.details-summary-grid .financial-result {
  background: #eff6ff;
  border-color: #93c5fd;
}

.details-summary-grid .financial-result.positive strong {
  color: #15803d;
}

.details-summary-grid .financial-result.negative strong {
  color: #b91c1c;
}

.indirect-summary {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.indirect-summary .emphasis {
  background: #f5f3ff;
  border-color: #c4b5fd;
}

.details-section {
  margin-top: 20px;
}

.details-section h3 {
  margin: 0 0 8px;
  font-size: 0.95rem;
}

.details-section h4 {
  margin: 12px 0 6px;
  font-size: 0.82rem;
}

.details-table {
  width: 100%;
  border-collapse: collapse;
}

.details-table th,
.details-table td {
  padding: 6px 8px;
  border-bottom: 1px solid #e2e8f0;
  text-align: left;
}

.details-table th {
  color: #64748b;
  font-size: 0.72rem;
  font-weight: 600;
}

.details-table td {
  font-size: 0.8rem;
}

.details-table .numeric {
  text-align: right;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.calculation-note {
  margin: 8px 0 0;
  font-size: 0.76rem;
}

.transfer-block {
  margin-top: 12px;
}

.transfer-groups {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.transfer-group {
  overflow: hidden;
  border: 1px solid #dbe3ee;
  border-radius: 8px;
  background: #ffffff;
}

.transfer-group summary {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto 22px;
  align-items: center;
  gap: 10px;
  padding: 9px 11px;
  background: #f8fafc;
  color: #1e293b;
  cursor: pointer;
  list-style: none;
  user-select: none;
}

.transfer-group summary::-webkit-details-marker {
  display: none;
}

.transfer-group summary:hover {
  background: #f1f5f9;
}

.transfer-group-name {
  min-width: 0;
  overflow: hidden;
  font-size: 0.84rem;
  font-weight: 700;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.transfer-group-total {
  color: #334155;
  font-size: 0.78rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.transfer-group-chevron {
  justify-self: center;
  color: #64748b;
  font-size: 0.95rem;
  transition: transform 0.15s ease;
}

.transfer-group[open] .transfer-group-chevron {
  transform: rotate(90deg);
}

.transfer-group-table {
  border-top: 1px solid #e2e8f0;
}

.transfer-group-table th:first-child,
.transfer-group-table td:first-child {
  padding-left: 18px;
}

.transfer-group-table tbody tr:last-child td {
  border-bottom: 0;
}

.graph-empty {
  margin: 0;
}

@media (max-width: 760px) {
  .node-details-backdrop {
    align-items: flex-start;
    padding: 10px;
  }

  .details-summary-grid {
    grid-template-columns: 1fr;
  }

  .indirect-summary {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>

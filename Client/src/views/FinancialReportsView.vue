<script setup>
import { computed, onMounted, ref } from 'vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import { formatPeriodSummary, periodQuery } from '../utils/period'
import {
  acceptWorkspacePeriod,
  hasGlobalPeriod,
  useGlobalPeriod,
} from '../settings/periodFilterStore'

const tabs = [
  {
    key: 'results',
    label: 'Финансовый результат',
    icon: 'fi-rr-chart-pie',
  },
  {
    key: 'distribution',
    label: 'Распределение',
    icon: 'fi-rr-arrows',
  },
  {
    key: 'calculation',
    label: 'Расчёт по статьям',
    icon: 'fi-rr-calculator-money',
  },
  {
    key: 'dynamics',
    label: 'Динамика',
    icon: 'fi-rr-chart-line-up',
  },
  {
    key: 'transfers',
    label: 'Взаиморасчёты',
    icon: 'fi-rr-handshake',
  },
  {
    key: 'services',
    label: 'Фактические услуги',
    icon: 'fi-rr-clipboard-list',
  },
  {
    key: 'quality',
    label: 'Контроль качества',
    icon: 'fi-rr-shield-check',
  },
]

const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
const amountFormatter = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 2,
})
const quantityFormatter = new Intl.NumberFormat('ru-RU', {
  maximumFractionDigits: 4,
})

const selectedPeriod = useGlobalPeriod()
const activeTab = ref('results')
const workspace = ref(null)
const loading = ref(false)
const error = ref('')
const filterSummary = computed(() => [formatPeriodSummary(selectedPeriod.value)])
const activeReportTableId = computed(() =>
  activeTab.value === 'quality'
    ? 'financial-reports-quality-issues'
    : `financial-reports-${activeTab.value}`,
)

async function loadWorkspace() {
  loading.value = true
  error.value = ''
  try {
    const hadPeriod = hasGlobalPeriod()
    const { from, to } = periodQuery(selectedPeriod.value)
    const result = await uiWorkspacesApi.getFinancialReports(null, null, from, to)
    if (!hadPeriod) acceptWorkspacePeriod(result)
    workspace.value = result
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

function formatAmount(value) {
  return amountFormatter.format(Number(value || 0))
}

function formatQuantity(value) {
  return quantityFormatter.format(Number(value || 0))
}

function formatPercent(value) {
  if (value === null || value === undefined) return '—'
  return `${Number(value).toLocaleString('ru-RU', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })} %`
}

function formatDate(value) {
  if (!value) return '—'
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('ru-RU')
}

function formatMonth(value) {
  const [year, month] = value.split('-').map(Number)
  return periodFormatter.format(new Date(year, month - 1, 1))
}

function hierarchyIndent(level) {
  return { paddingLeft: `${Math.max(0, Number(level || 1) - 1) * 18}px` }
}

function resultClass(value) {
  if (Number(value) > 0) return 'amount-income'
  if (Number(value) < 0) return 'amount-expense'
  return ''
}

function documentTypeClass(row) {
  if (row.sourceDocumentType === 'ServiceCostCalculationDocument') {
    return 'document-calculation'
  }
  if (row.sourceDocumentType === 'ConditionallyFixedExpense') {
    return 'document-fixed'
  }
  return row.typeId === 1 ? 'document-income' : 'document-expense'
}

onMounted(loadWorkspace)
</script>

<template>
  <div>
    <PageHeader
      title="Финансовые отчёты"
      description="Отчёты формируются на сервере по регистру доходов и расходов, иерархии подразделений, фактическим услугам и результатам распределения. Группы показывают сумму всех вложенных подразделений; общесистемные итоги не включают строки групп повторно."
    />

    <FilterPanel :summary="filterSummary" :table-id="activeReportTableId">
      <div class="report-filter-fields">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="financial-report-period"
            v-model="selectedPeriod"
            @change="loadWorkspace"
          />
        </div>
      </div>
    </FilterPanel>

    <p v-if="error" class="error">{{ error }}</p>

    <div v-if="loading && !workspace" class="card">
      <p class="muted">Загрузка отчётов…</p>
    </div>

    <template v-if="workspace">
      <div class="summary-grid" aria-label="Общие финансовые итоги">
        <div class="card summary-card">
          <span class="summary-label">Доходы</span>
          <strong class="summary-value amount-income">
            {{ formatAmount(workspace.summary.incomeAmount) }}
          </strong>
          <span class="summary-note">Рентабельность: {{ formatPercent(workspace.summary.profitabilityPercent) }}</span>
        </div>
        <div class="card summary-card">
          <span class="summary-label">Расходы</span>
          <strong class="summary-value">
            {{ formatAmount(workspace.summary.expenseAmount) }}
          </strong>
          <span class="summary-note">
            Собственные {{ formatAmount(workspace.summary.ownExpenseAmount) }} ·
            косвенные {{ formatAmount(workspace.summary.indirectExpenseAmount) }}
          </span>
        </div>
        <div class="card summary-card">
          <span class="summary-label">Финансовый результат</span>
          <strong
            class="summary-value"
            :class="resultClass(workspace.summary.financialResult)"
          >
            {{ formatAmount(workspace.summary.financialResult) }}
          </strong>
          <span class="summary-note">Доходы минус расходы</span>
        </div>
        <div class="card summary-card">
          <span class="summary-label">Косвенные переносы</span>
          <strong class="summary-value">
            {{ formatAmount(workspace.summary.transferAmount) }}
          </strong>
          <span class="summary-note">
            Внутри групп {{ formatAmount(workspace.summary.internalGroupTransferAmount) }} ·
            между группами {{ formatAmount(workspace.summary.externalTransferAmount) }}
          </span>
        </div>
      </div>

      <div class="card report-tabs" role="tablist" aria-label="Виды финансовых отчётов">
        <button
          v-for="tab in tabs"
          :id="`financial-report-tab-${tab.key}`"
          :key="tab.key"
          class="report-tab"
          :class="{ active: activeTab === tab.key }"
          type="button"
          role="tab"
          :aria-selected="activeTab === tab.key"
          aria-controls="financial-report-panel"
          :disabled="loading"
          @click="activeTab = tab.key"
        >
          <i class="fi" :class="tab.icon" aria-hidden="true"></i>
          <span>{{ tab.label }}</span>
          <span
            v-if="tab.key === 'quality' && (workspace.qualityControl.errorCount || workspace.qualityControl.warningCount)"
            class="tab-count"
            :class="{ error: workspace.qualityControl.errorCount > 0 }"
          >
            {{ workspace.qualityControl.errorCount + workspace.qualityControl.warningCount }}
          </span>
        </button>
      </div>

      <div
        id="financial-report-panel"
        :aria-labelledby="`financial-report-tab-${activeTab}`"
        role="tabpanel"
        class="report-panel"
      >
        <div v-if="loading" class="card">
          <p class="muted">Обновление отчётов…</p>
        </div>

        <div v-else-if="activeTab === 'results'" class="card table-card">
          <DataTableTools
            table-id="financial-reports-results"
            export-name="Финансовый результат"
          />
          <table v-if="workspace.financialResults.length">
            <thead>
              <tr>
                <th>Подразделение</th>
                <th class="number-column">Доходы</th>
                <th class="number-column">Собственные расходы</th>
                <th class="number-column">Косвенные расходы</th>
                <th class="number-column">Расходы всего</th>
                <th class="number-column">Финансовый результат</th>
                <th class="number-column">Рентабельность</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="row in workspace.financialResults"
                :key="row.subdivisionId"
                :class="{ 'group-row': row.isGroup }"
              >
                <td>
                  <span class="hierarchy-name" :style="hierarchyIndent(row.level)">
                    <i
                      v-if="row.isGroup"
                      class="fi fi-rr-folders hierarchy-icon"
                      aria-hidden="true"
                    ></i>
                    {{ row.subdivisionName }}
                  </span>
                </td>
                <td class="number-cell amount-income">{{ formatAmount(row.incomeAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.ownExpenseAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.indirectExpenseAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.expenseAmount) }}</td>
                <td class="number-cell strong" :class="resultClass(row.financialResult)">
                  {{ formatAmount(row.financialResult) }}
                </td>
                <td class="number-cell">{{ formatPercent(row.profitabilityPercent) }}</td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">Иерархия подразделений пуста.</p>
        </div>

        <div v-else-if="activeTab === 'distribution'" class="card table-card">
          <DataTableTools
            table-id="financial-reports-distribution"
            export-name="Распределение доходов и расходов"
          />
          <table v-if="workspace.incomeExpenseDistribution.length">
            <thead>
              <tr>
                <th>Дата</th>
                <th>Документ-источник</th>
                <th>Источник</th>
                <th>Получатель</th>
                <th>Статья</th>
                <th>Вид</th>
                <th>Тип</th>
                <th class="number-column">Сумма</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(row, index) in workspace.incomeExpenseDistribution" :key="index">
                <td class="nowrap">{{ formatDate(row.operationDate) }}</td>
                <td>
                  <div class="document-cell">
                    <span class="document-badge" :class="documentTypeClass(row)">
                      {{ row.sourceDocumentTypeName }}
                    </span>
                    <span v-if="row.sourceDocumentNumber" class="document-number">
                      {{ row.sourceDocumentNumber }}
                    </span>
                  </div>
                </td>
                <td>
                  <div class="cell-stack">
                    <span>{{ row.sourceSubdivisionName }}</span>
                    <span v-if="row.sourceGroupName" class="cell-note">
                      Группа: {{ row.sourceGroupName }}
                    </span>
                  </div>
                </td>
                <td>
                  <div class="cell-stack">
                    <span>{{ row.recipientSubdivisionName }}</span>
                    <span v-if="row.recipientGroupName" class="cell-note">
                      Группа: {{ row.recipientGroupName }}
                    </span>
                    <span
                      v-if="row.isInternalGroupTransfer"
                      class="scope-badge internal-group"
                    >
                      внутри группы
                    </span>
                    <span
                      v-else-if="row.isInternalTransfer"
                      class="scope-badge external-group"
                    >
                      между группами
                    </span>
                  </div>
                </td>
                <td>{{ row.articleName }}</td>
                <td>
                  <span
                    class="kind-badge"
                    :class="row.incomeExpenseKindId === 2 ? 'kind-indirect' : 'kind-own'"
                  >
                    {{ row.incomeExpenseKindName }}
                  </span>
                </td>
                <td>
                  <span class="type-badge" :class="`type-${row.typeId}`">
                    {{ row.typeName }}
                  </span>
                </td>
                <td
                  class="number-cell strong"
                  :class="row.typeId === 1 ? 'amount-income' : 'amount-expense'"
                >
                  {{ formatAmount(row.amount) }}
                </td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">За выбранный месяц записей доходов и расходов нет.</p>
        </div>

        <div v-else-if="activeTab === 'calculation'" class="card table-card">
          <DataTableTools
            table-id="financial-reports-calculation"
            export-name="Расчёт доходов и расходов"
          />
          <table v-if="workspace.incomeExpenseCalculations.length">
            <thead>
              <tr>
                <th>Подразделение</th>
                <th>Статья</th>
                <th class="number-column">Доходы</th>
                <th class="number-column">Собственные расходы</th>
                <th class="number-column">Косвенные расходы</th>
                <th class="number-column">Расходы всего</th>
                <th class="number-column">Финансовый результат</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="(row, index) in workspace.incomeExpenseCalculations"
                :key="`${row.subdivisionId}-${row.articleId}-${index}`"
                :class="{ 'group-row': row.isGroup }"
              >
                <td>
                  <span class="hierarchy-name" :style="hierarchyIndent(row.level)">
                    <i
                      v-if="row.isGroup"
                      class="fi fi-rr-folders hierarchy-icon"
                      aria-hidden="true"
                    ></i>
                    {{ row.subdivisionName }}
                  </span>
                </td>
                <td>{{ row.articleName }}</td>
                <td class="number-cell amount-income">{{ formatAmount(row.incomeAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.ownExpenseAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.indirectExpenseAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.expenseAmount) }}</td>
                <td class="number-cell strong" :class="resultClass(row.financialResult)">
                  {{ formatAmount(row.financialResult) }}
                </td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">Нет данных для расчёта по статьям.</p>
        </div>

        <div v-else-if="activeTab === 'dynamics'" class="card table-card">
          <DataTableTools
            table-id="financial-reports-dynamics"
            export-name="Динамика финансового результата"
          />
          <table v-if="workspace.financialResultDynamics.length">
            <thead>
              <tr>
                <th>Месяц</th>
                <th class="number-column">Доходы</th>
                <th class="number-column">Собственные расходы</th>
                <th class="number-column">Косвенные расходы</th>
                <th class="number-column">Расходы всего</th>
                <th class="number-column">Финансовый результат</th>
                <th class="number-column">К предыдущему месяцу</th>
                <th class="number-column">Нарастающий итог</th>
                <th class="number-column">Рентабельность</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in workspace.financialResultDynamics" :key="row.monthKey">
                <td class="month-cell">{{ formatMonth(row.monthKey) }}</td>
                <td class="number-cell amount-income">{{ formatAmount(row.incomeAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.ownExpenseAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.indirectExpenseAmount) }}</td>
                <td class="number-cell">{{ formatAmount(row.expenseAmount) }}</td>
                <td class="number-cell strong" :class="resultClass(row.financialResult)">
                  {{ formatAmount(row.financialResult) }}
                </td>
                <td class="number-cell" :class="resultClass(row.monthOverMonthChange)">
                  {{ row.monthOverMonthChange === null ? '—' : formatAmount(row.monthOverMonthChange) }}
                </td>
                <td class="number-cell strong" :class="resultClass(row.yearToDateFinancialResult)">
                  {{ formatAmount(row.yearToDateFinancialResult) }}
                </td>
                <td class="number-cell">{{ formatPercent(row.profitabilityPercent) }}</td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">Нет данных для динамики.</p>
        </div>

        <div v-else-if="activeTab === 'transfers'" class="card table-card">
          <DataTableTools
            table-id="financial-reports-transfers"
            export-name="Взаиморасчёты подразделений"
          />
          <table v-if="workspace.subdivisionTransfers.length">
            <thead>
              <tr>
                <th>Подразделение-источник</th>
                <th>Подразделение-получатель</th>
                <th>Статья</th>
                <th>Направление</th>
                <th class="number-column">Сумма переноса</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="(row, index) in workspace.subdivisionTransfers"
                :key="`${row.sourceSubdivisionId}-${row.recipientSubdivisionId}-${row.articleId}-${index}`"
              >
                <td>
                  <div class="cell-stack">
                    <span>{{ row.sourceSubdivisionName }}</span>
                    <span v-if="row.sourceGroupName" class="cell-note">
                      {{ row.sourceGroupName }}
                    </span>
                  </div>
                </td>
                <td>
                  <div class="cell-stack">
                    <span>{{ row.recipientSubdivisionName }}</span>
                    <span v-if="row.recipientGroupName" class="cell-note">
                      {{ row.recipientGroupName }}
                    </span>
                  </div>
                </td>
                <td>{{ row.articleName }}</td>
                <td>
                  <span
                    class="scope-badge"
                    :class="row.isInternalGroupTransfer ? 'internal-group' : 'external-group'"
                  >
                    {{ row.isInternalGroupTransfer ? 'внутри группы' : 'между группами' }}
                  </span>
                </td>
                <td class="number-cell strong">{{ formatAmount(row.amount) }}</td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">Косвенные переносы между подразделениями отсутствуют.</p>
        </div>

        <div v-else-if="activeTab === 'services'" class="card table-card">
          <DataTableTools
            table-id="financial-reports-services"
            export-name="Фактические услуги"
          />
          <table v-if="workspace.actualServices.length">
            <thead>
              <tr>
                <th>Подразделение-исполнитель</th>
                <th>Подразделение-получатель</th>
                <th>Услуга</th>
                <th>Направление</th>
                <th class="number-column">Количество</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="(row, index) in workspace.actualServices"
                :key="`${row.sourceSubdivisionId}-${row.recipientSubdivisionId}-${row.providedServiceId}-${index}`"
              >
                <td>
                  <div class="cell-stack">
                    <span>{{ row.sourceSubdivisionName }}</span>
                    <span v-if="row.sourceGroupName" class="cell-note">
                      {{ row.sourceGroupName }}
                    </span>
                  </div>
                </td>
                <td>
                  <div class="cell-stack">
                    <span>{{ row.recipientSubdivisionName }}</span>
                    <span v-if="row.recipientGroupName" class="cell-note">
                      {{ row.recipientGroupName }}
                    </span>
                  </div>
                </td>
                <td>{{ row.providedServiceName }}</td>
                <td>
                  <span
                    class="scope-badge"
                    :class="row.isInternalGroupTransfer ? 'internal-group' : 'external-group'"
                  >
                    {{ row.isInternalGroupTransfer ? 'внутри группы' : 'между группами' }}
                  </span>
                </td>
                <td class="number-cell strong">{{ formatQuantity(row.quantity) }}</td>
              </tr>
            </tbody>
          </table>
          <p v-else class="muted">Фактические услуги за выбранный месяц не зарегистрированы.</p>
        </div>

        <template v-else-if="activeTab === 'quality'">
          <div class="quality-summary">
            <div class="card quality-stat error-stat">
              <span class="summary-label">Ошибки</span>
              <strong>{{ workspace.qualityControl.errorCount }}</strong>
            </div>
            <div class="card quality-stat warning-stat">
              <span class="summary-label">Предупреждения</span>
              <strong>{{ workspace.qualityControl.warningCount }}</strong>
            </div>
          </div>

          <div v-if="workspace.qualityControl.summary.length" class="card table-card quality-summary-table">
            <DataTableTools
              table-id="financial-reports-quality-summary"
              export-name="Контроль качества — сводка"
            />
            <table>
              <thead>
                <tr>
                  <th>Категория</th>
                  <th>Уровень</th>
                  <th class="number-column">Количество</th>
                  <th class="number-column">Сумма</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="row in workspace.qualityControl.summary" :key="row.code">
                  <td>{{ row.title }}</td>
                  <td>
                    <span class="severity-badge" :class="row.severity">
                      {{ row.severity === 'error' ? 'Ошибка' : 'Предупреждение' }}
                    </span>
                  </td>
                  <td class="number-cell">{{ row.count }}</td>
                  <td class="number-cell">
                    {{ row.amount ? formatAmount(row.amount) : '—' }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="card table-card">
            <DataTableTools
              table-id="financial-reports-quality-issues"
              export-name="Контроль качества — проблемы"
            />
            <table v-if="workspace.qualityControl.issues.length">
              <thead>
                <tr>
                  <th>Уровень</th>
                  <th>Проблема</th>
                  <th>Подразделение</th>
                  <th>Описание</th>
                  <th class="number-column">Сумма</th>
                </tr>
              </thead>
              <tbody>
                <tr
                  v-for="(issue, index) in workspace.qualityControl.issues"
                  :key="`${issue.code}-${issue.subdivisionId}-${index}`"
                >
                  <td>
                    <span class="severity-badge" :class="issue.severity">
                      {{ issue.severity === 'error' ? 'Ошибка' : 'Предупреждение' }}
                    </span>
                  </td>
                  <td>{{ issue.title }}</td>
                  <td>{{ issue.subdivisionName || '—' }}</td>
                  <td class="issue-message">{{ issue.message }}</td>
                  <td class="number-cell">
                    {{ issue.amount === null ? '—' : formatAmount(issue.amount) }}
                  </td>
                </tr>
              </tbody>
            </table>
            <p v-else class="muted">Проблем в исходных данных не найдено.</p>
          </div>
        </template>
      </div>
    </template>
  </div>
</template>

<style scoped>
.report-filter-fields {
  width: min(320px, 100%);
}

.report-filter-fields .form-field {
  margin-bottom: 0;
}

.summary-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
  margin-bottom: 16px;
}

.summary-card {
  display: flex;
  flex-direction: column;
  gap: 7px;
  min-width: 0;
  padding: 16px 18px;
}

.summary-label {
  color: var(--muted);
  font-size: 0.8rem;
}

.summary-value {
  overflow: hidden;
  font-size: 1.28rem;
  font-variant-numeric: tabular-nums;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.summary-note {
  color: var(--muted);
  font-size: 0.74rem;
  line-height: 1.35;
}

.report-tabs {
  display: flex;
  gap: 4px;
  padding: 4px;
  overflow-x: auto;
  overscroll-behavior: contain;
}

.report-tab {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  flex: 0 0 auto;
  padding: 8px 11px;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: #475569;
  font-size: 0.84rem;
  white-space: nowrap;
}

.report-tab:hover:not(:disabled) {
  background: #f1f5f9;
  color: #1d4ed8;
}

.report-tab.active {
  background: #eff6ff;
  color: #1d4ed8;
  font-weight: 600;
}

.report-tab i {
  font-size: 0.92rem;
}

.tab-count {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 19px;
  height: 19px;
  padding: 0 5px;
  border-radius: 999px;
  background: #fef3c7;
  color: #92400e;
  font-size: 0.7rem;
  font-weight: 700;
}

.tab-count.error {
  background: #fee2e2;
  color: #b91c1c;
}

.report-panel {
  margin-top: 12px;
}

.table-card {
  width: 100%;
  overflow-x: auto;
  padding: 0;
}

.table-card table {
  min-width: 760px;
}

.number-column,
.number-cell {
  text-align: right;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.strong {
  font-weight: 700;
}

.group-row > td {
  background: #f8fafc;
  font-weight: 600;
}

.hierarchy-name {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-width: 180px;
}

.hierarchy-icon {
  color: #64748b;
  font-size: 0.88rem;
}

.amount-income {
  color: #15803d;
}

.amount-expense {
  color: #b91c1c;
}

.nowrap {
  white-space: nowrap;
}

.document-cell,
.cell-stack {
  display: flex;
  align-items: flex-start;
  flex-direction: column;
  gap: 4px;
}

.document-badge,
.kind-badge,
.scope-badge,
.severity-badge {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  padding: 2px 8px;
  border-radius: 999px;
  font-size: 0.72rem;
  font-weight: 600;
  line-height: 1.35;
  white-space: nowrap;
}

.document-number {
  color: #475569;
  font-size: 0.78rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.document-income {
  background: #dcfce7;
  color: #166534;
}

.document-expense {
  background: #fee2e2;
  color: #991b1b;
}

.document-fixed {
  background: #fef3c7;
  color: #92400e;
}

.document-calculation {
  background: #e0e7ff;
  color: #3730a3;
}

.cell-note {
  color: var(--muted);
  font-size: 0.74rem;
}

.kind-own {
  background: #e2e8f0;
  color: #334155;
}

.kind-indirect {
  background: #f3e8ff;
  color: #7e22ce;
}

.internal-group {
  background: #dbeafe;
  color: #1d4ed8;
}

.external-group {
  background: #f1f5f9;
  color: #475569;
}

.month-cell {
  min-width: 140px;
  text-transform: capitalize;
  white-space: nowrap;
}

.quality-summary {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 220px));
  gap: 12px;
  margin-bottom: 12px;
}

.quality-stat {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 12px 16px;
}

.quality-stat strong {
  font-size: 1.3rem;
}

.error-stat {
  border-left: 4px solid #dc2626;
}

.error-stat strong {
  color: #b91c1c;
}

.warning-stat {
  border-left: 4px solid #d97706;
}

.warning-stat strong {
  color: #b45309;
}

.quality-summary-table {
  margin-bottom: 12px;
}

.severity-badge.error {
  background: #fee2e2;
  color: #b91c1c;
}

.severity-badge.warning {
  background: #fef3c7;
  color: #92400e;
}

.issue-message {
  min-width: 300px;
  max-width: 620px;
  line-height: 1.4;
}

@media (max-width: 1100px) {
  .summary-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 640px) {
  .summary-grid,
  .quality-summary {
    grid-template-columns: 1fr;
  }
}
</style>

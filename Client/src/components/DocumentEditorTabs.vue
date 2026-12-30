<script setup>
import { ref, watch } from 'vue'

const props = defineProps({
  documentId: {
    type: String,
    default: null,
  },
  createdBy: {
    type: String,
    default: null,
  },
  updatedBy: {
    type: String,
    default: null,
  },
  extraTabLabel: {
    type: String,
    default: '',
  },
})

const activeTab = ref('document')

watch(
  () => props.documentId,
  () => {
    activeTab.value = 'document'
  },
)
</script>

<template>
  <template v-if="documentId === null">
    <slot />
  </template>
  <template v-else>
    <div class="editor-tabs" role="tablist" aria-label="Разделы документа">
      <button
        type="button"
        role="tab"
        class="editor-tab"
        :class="{ active: activeTab === 'document' }"
        :aria-selected="activeTab === 'document'"
        aria-controls="document-editor-tab-panel"
        @click="activeTab = 'document'"
      >
        Документ
      </button>
      <button
        v-if="$slots.extra && extraTabLabel"
        type="button"
        role="tab"
        class="editor-tab"
        :class="{ active: activeTab === 'extra' }"
        :aria-selected="activeTab === 'extra'"
        aria-controls="document-editor-tab-panel"
        @click="activeTab = 'extra'"
      >
        {{ extraTabLabel }}
      </button>
      <button
        type="button"
        role="tab"
        class="editor-tab"
        :class="{ active: activeTab === 'technical' }"
        :aria-selected="activeTab === 'technical'"
        aria-controls="document-editor-tab-panel"
        @click="activeTab = 'technical'"
      >
        Технические данные
      </button>
    </div>

    <div
      id="document-editor-tab-panel"
      class="editor-tab-panel"
      role="tabpanel"
    >
      <slot v-if="activeTab === 'document'" />

      <slot v-else-if="activeTab === 'extra'" name="extra" />

      <dl v-else class="technical-data">
        <div class="technical-row">
          <dt>ID документа</dt>
          <dd><code>{{ documentId }}</code></dd>
        </div>
        <div class="technical-row">
          <dt>Автор</dt>
          <dd>{{ createdBy || '—' }}</dd>
        </div>
        <div class="technical-row">
          <dt>Последний редактор</dt>
          <dd>{{ updatedBy || '—' }}</dd>
        </div>
      </dl>
    </div>
  </template>
</template>

<style scoped>
.editor-tabs {
  display: flex;
  align-items: flex-end;
  gap: 4px;
  margin-bottom: 14px;
  border-bottom: 1px solid var(--border);
}

.editor-tab {
  margin-bottom: -1px;
  padding: 7px 13px;
  border: 1px solid transparent;
  border-radius: 7px 7px 0 0;
  background: transparent;
  color: var(--muted);
  font-weight: 500;
}

.editor-tab:hover {
  background: #f3f4f6;
  color: var(--text);
}

.editor-tab.active {
  border-color: var(--border);
  border-bottom-color: var(--card);
  background: var(--card);
  color: var(--text);
  font-weight: 600;
}

.technical-data {
  margin: 0;
  overflow: hidden;
  border: 1px solid var(--border);
  border-radius: 8px;
}

.technical-row {
  display: grid;
  grid-template-columns: minmax(150px, 220px) minmax(0, 1fr);
  gap: 16px;
  padding: 10px 12px;
  border-bottom: 1px solid var(--border);
}

.technical-row:last-child {
  border-bottom: 0;
}

.technical-row dt {
  color: var(--muted);
  font-size: 0.85rem;
}

.technical-row dd {
  min-width: 0;
  margin: 0;
  overflow-wrap: anywhere;
}

.technical-row code {
  font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
  font-size: 0.9rem;
}

@media (max-width: 520px) {
  .technical-row {
    grid-template-columns: 1fr;
    gap: 3px;
  }
}
</style>

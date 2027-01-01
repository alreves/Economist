<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import PageHeader from '../components/PageHeader.vue'
import { subdivisionsApi } from '../api/subdivisions'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import { buildGroupOptions } from '../utils/hierarchy'

const items = ref([])
const allItems = ref([])
const loading = ref(false)
const error = ref('')
const formError = ref('')
const saving = ref(false)
const showForm = ref(false)
const editingId = ref(null)
const currentFolderId = ref(null)
const breadcrumbs = ref([])
const form = reactive({
  name: '',
  description: '',
  isFolder: false,
  parentId: '',
})

function compareItems(a, b) {
  if (a.isFolder !== b.isFolder) return a.isFolder ? -1 : 1
  return a.name.localeCompare(b.name)
}

const currentItems = computed(() => [...items.value].sort(compareItems))
const parentGroupOptions = computed(() =>
  buildGroupOptions(allItems.value, editingId.value),
)
const formTitle = computed(() => {
  if (editingId.value !== null) {
    return form.isFolder ? 'Редактировать группу' : 'Редактировать подразделение'
  }
  return form.isFolder ? 'Создать группу' : 'Создать подразделение'
})

async function load() {
  loading.value = true
  error.value = ''

  try {
    const workspace = await uiWorkspacesApi.getSubdivisionHierarchy(currentFolderId.value)
    items.value = workspace.children
    breadcrumbs.value = workspace.path
    allItems.value = workspace.all
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

function openCreate(parentId, isFolder) {
  editingId.value = null
  form.name = ''
  form.description = ''
  form.isFolder = isFolder
  form.parentId = parentId ?? ''
  formError.value = ''
  showForm.value = true
}

function openCreateElement() {
  openCreate(currentFolderId.value, false)
}

function openCreateFolder() {
  openCreate(currentFolderId.value, true)
}

function openEdit(item) {
  editingId.value = item.id
  form.name = item.name
  form.description = item.description ?? ''
  form.isFolder = item.isFolder
  form.parentId = item.parentId ?? ''
  formError.value = ''
  showForm.value = true
}

function closeForm() {
  showForm.value = false
  editingId.value = null
  formError.value = ''
}

async function save() {
  saving.value = true
  formError.value = ''
  const payload = {
    name: form.name,
    description: form.description || null,
    isFolder: form.isFolder,
    parentId: form.parentId === '' ? null : Number(form.parentId),
  }

  try {
    if (editingId.value === null) {
      await subdivisionsApi.create(payload)
    } else {
      await subdivisionsApi.update(editingId.value, payload)
    }
    closeForm()
    await load()
  } catch (e) {
    formError.value = e.message
  } finally {
    saving.value = false
  }
}

async function remove(item) {
  const message = item.isFolder
    ? `Удалить группу «${item.name}» и все вложенные элементы?`
    : `Удалить подразделение «${item.name}»?`
  if (!confirm(message)) return

  error.value = ''
  try {
    await subdivisionsApi.remove(item.id)
    await load()
  } catch (e) {
    error.value = e.message
  }
}

function openFolder(item) {
  if (!item.isFolder) return
  currentFolderId.value = item.id
  load()
}

function goToFolder(id) {
  currentFolderId.value = id
  load()
}

function goRoot() {
  currentFolderId.value = null
  load()
}

onMounted(load)
</script>

<template>
  <div>
    <PageHeader title="Подразделения">
      <template #actions>
        <button
          class="icon-button page-action primary"
          type="button"
          title="Создать подразделение"
          aria-label="Создать подразделение"
          @click="openCreateElement"
        >
          <i class="fi fi-rr-add" aria-hidden="true"></i>
        </button>
        <button
          class="icon-button page-action"
          type="button"
          title="Создать группу"
          aria-label="Создать группу"
          @click="openCreateFolder"
        >
          <i class="fi fi-rr-add-folder" aria-hidden="true"></i>
        </button>
      </template>
    </PageHeader>

    <nav class="breadcrumbs" aria-label="Навигационная цепочка">
      <button class="crumb-link" type="button" @click="goRoot">Подразделения</button>
      <template v-for="crumb in breadcrumbs" :key="crumb.id">
        <span class="crumb-sep">/</span>
        <i class="fi fi-rr-folder crumb-icon" aria-hidden="true"></i>
        <button class="crumb-link" type="button" @click="goToFolder(crumb.id)">
          {{ crumb.name }}
        </button>
      </template>
    </nav>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="card table-card">
      <DataTableTools
        table-id="subdivisions"
        export-name="Подразделения"
      />
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="currentItems.length">
        <thead>
          <tr>
            <th>Наименование</th>
            <th>Описание</th>
            <th class="action-column">Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="item in currentItems"
            :key="item.id"
            class="editable-row"
            @dblclick="openEdit(item)"
          >
            <td>
              <div v-if="item.isFolder" class="folder-cell">
                <i class="fi fi-rr-folder folder-icon" aria-hidden="true"></i>
                <button class="folder-link" type="button" @click="openFolder(item)">
                  {{ item.name }}
                </button>
              </div>
              <span v-else>{{ item.name }}</span>
            </td>
            <td>{{ item.description || '—' }}</td>
            <td>
              <div class="actions" @dblclick.stop>
                <template v-if="item.isFolder">
                  <button
                    class="icon-button"
                    type="button"
                    title="Добавить подразделение"
                    aria-label="Добавить подразделение"
                    @click="openCreate(item.id, false)"
                  >
                    <i class="fi fi-rr-add" aria-hidden="true"></i>
                  </button>
                  <button
                    class="icon-button"
                    type="button"
                    title="Добавить группу"
                    aria-label="Добавить группу"
                    @click="openCreate(item.id, true)"
                  >
                    <i class="fi fi-rr-add-folder" aria-hidden="true"></i>
                  </button>
                </template>
                <button
                  class="icon-button"
                  type="button"
                  title="Редактировать"
                  aria-label="Редактировать"
                  @click="openEdit(item)"
                >
                  <i class="fi fi-rr-pencil" aria-hidden="true"></i>
                </button>
                <button
                  class="icon-button danger"
                  type="button"
                  title="Удалить"
                  aria-label="Удалить"
                  @click="remove(item)"
                >
                  <i class="fi fi-rr-trash" aria-hidden="true"></i>
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">В этом разделе пока нет групп и подразделений.</p>
    </div>

    <Teleport to="body">
      <div
        v-if="showForm"
        class="subdivision-modal-backdrop"
        @click.self="!saving && closeForm()"
      >
        <div
          v-resize-persist="'subdivision-editor'"
          class="card subdivision-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="subdivision-modal-title"
        >
          <div class="modal-header">
            <h2 id="subdivision-modal-title">{{ formTitle }}</h2>
            <button
              class="icon-button modal-close"
              type="button"
              title="Закрыть"
              aria-label="Закрыть"
              :disabled="saving"
              @click="closeForm"
            >
              <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
            </button>
          </div>

          <form @submit.prevent="save">
            <p v-if="formError" class="error modal-error">{{ formError }}</p>

            <div class="form-field">
              <label for="subdivision-name">Наименование</label>
              <input
                id="subdivision-name"
                v-model="form.name"
                maxlength="200"
                placeholder="Например, хирургический корпус"
                required
              />
            </div>
            <div class="form-field">
              <label for="subdivision-parent">Группа</label>
              <AppSelect
                id="subdivision-parent"
                v-model="form.parentId"
                :options="parentGroupOptions"
                empty-label="Верхний уровень"
                aria-label="Группа подразделения"
              />
            </div>
            <div class="form-field">
              <label for="subdivision-description">Описание</label>
              <textarea
                id="subdivision-description"
                v-model="form.description"
                maxlength="2000"
              />
            </div>
            <div class="modal-actions">
              <button type="submit" class="primary" :disabled="saving">
                {{ saving ? 'Сохранение…' : 'Сохранить' }}
              </button>
              <button type="button" :disabled="saving" @click="closeForm">Отмена</button>
            </div>
          </form>
        </div>
      </div>
    </Teleport>
  </div>
</template>

<style scoped>
.breadcrumbs {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  margin-bottom: 18px;
  font-size: 0.9rem;
}

.crumb-link {
  padding: 0;
  border: 0;
  background: transparent;
  color: #2563eb;
  font: inherit;
}

.crumb-link:hover {
  text-decoration: underline;
}

.crumb-sep {
  color: #9ca3af;
}

.crumb-icon,
.folder-icon {
  font-size: 1rem;
}

.folder-cell {
  display: flex;
  align-items: center;
  gap: 6px;
}

.folder-link {
  display: inline-flex;
  align-items: center;
  padding: 0;
  border: 0;
  background: transparent;
  color: #1f2937;
  font: inherit;
}

.folder-link:hover {
  color: #2563eb;
  text-decoration: underline;
}

.subdivision-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1000;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  overflow-y: auto;
  background: rgba(15, 23, 42, 0.5);
}

.subdivision-modal {
  width: min(620px, 100%);
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 16px;
}

.modal-header h2 {
  margin: 0;
  font-size: 1.1rem;
}

.modal-error {
  padding: 8px 10px;
  border: 1px solid #fecaca;
  border-radius: 6px;
  background: #fef2f2;
}

.modal-actions {
  display: flex;
  gap: 8px;
}

.table-card {
  overflow-x: auto;
}

.action-column {
  width: 210px;
}

@media (max-width: 620px) {
  .subdivision-modal-backdrop {
    align-items: flex-start;
    padding: 10px;
  }

  .action-column {
    width: auto;
  }
}
</style>

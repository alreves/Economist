<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { incomeExpensesItemsApi } from '../api/incomeExpensesItems'

const items = ref([])
const loading = ref(false)
const error = ref('')
const saving = ref(false)
const showForm = ref(false)
const editingId = ref(null)
const currentFolderId = ref(null)
const breadcrumbs = ref([])
const form = reactive({ name: '', typeId: 1, parentId: null, isFolder: false })

const TYPE_LABELS = {
  1: 'Income',
  2: 'Expenses',
}

function compareItems(a, b) {
  if (a.isFolder !== b.isFolder) return a.isFolder ? -1 : 1
  if (a.typeId !== b.typeId) return a.typeId - b.typeId
  return a.name.localeCompare(b.name)
}

const currentItems = computed(() => [...items.value].sort(compareItems))

const formTitle = computed(() => {
  if (editingId.value !== null) return 'Edit item'
  return form.isFolder ? 'Create folder' : 'Create element'
})

async function load() {
  loading.value = true
  error.value = ''
  try {
    const [children, path] = await Promise.all([
      incomeExpensesItemsApi.getChildren(currentFolderId.value),
      currentFolderId.value === null
        ? Promise.resolve([])
        : incomeExpensesItemsApi.getPath(currentFolderId.value),
    ])
    items.value = children
    breadcrumbs.value = path
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

function openCreate(parentId, isFolder, typeId) {
  editingId.value = null
  form.name = ''
  form.parentId = parentId
  form.isFolder = isFolder
  form.typeId = isFolder ? null : typeId ?? 1
  showForm.value = true
}

function openCreateElement(parentId) {
  openCreate(parentId, false, 1)
}

function openCreateFolder(parentId) {
  openCreate(parentId, true, null)
}

function openEdit(item) {
  editingId.value = item.id
  form.name = item.name
  form.typeId = item.typeId ?? 1
  form.parentId = currentFolderId.value
  form.isFolder = item.isFolder
  showForm.value = true
}

function closeForm() {
  showForm.value = false
  editingId.value = null
}

async function save() {
  saving.value = true
  error.value = ''
  const payload = {
    name: form.name,
    isFolder: form.isFolder,
    typeId: form.isFolder ? null : form.typeId,
    parentId: form.parentId,
  }

  try {
    if (editingId.value === null) {
      await incomeExpensesItemsApi.create(payload)
    } else {
      await incomeExpensesItemsApi.update(editingId.value, payload)
    }
    closeForm()
    await load()
  } catch (e) {
    error.value = e.message
  } finally {
    saving.value = false
  }
}

async function remove(item) {
  if (!confirm(`Delete "${item.name}" and all nested items?`)) return
  error.value = ''
  try {
    await incomeExpensesItemsApi.remove(item.id)
    await load()
  } catch (e) {
    error.value = e.message
  }
}

function openFolder(item) {
  if (item.isFolder) {
    currentFolderId.value = item.id
    load()
  }
}

function goToFolder(id) {
  currentFolderId.value = id
  load()
}

function goRoot() {
  currentFolderId.value = null
  load()
}

function typeLabel(typeId) {
  return TYPE_LABELS[typeId] || typeId
}

onMounted(load)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Income / Expenses items</h1>
      <div class="actions header-actions">
        <button
          class="icon-button page-action primary"
          type="button"
          title="New element"
          aria-label="New element"
          @click="openCreateElement(currentFolderId)"
        >
          ➕
        </button>
        <button
          class="icon-button page-action"
          type="button"
          title="New folder"
          aria-label="New folder"
          @click="openCreateFolder(currentFolderId)"
        >
          📁
        </button>
      </div>
    </div>

    <nav class="breadcrumbs" aria-label="Breadcrumb">
      <button class="crumb-link" type="button" @click="goRoot">Home</button>
      <template v-for="crumb in breadcrumbs" :key="crumb.id">
        <span class="crumb-sep">/</span>
        <span class="crumb-icon">📁</span>
        <button class="crumb-link" type="button" @click="goToFolder(crumb.id)">{{ crumb.name }}</button>
      </template>
    </nav>

    <p v-if="error" class="error">{{ error }}</p>

    <div v-if="showForm" class="card" style="margin-bottom: 20px">
      <h2 style="margin-top: 0; font-size: 1.1rem">
        {{ formTitle }}
      </h2>
      <form @submit.prevent="save">
        <div class="form-field">
          <label for="ie-name">Name</label>
          <input id="ie-name" v-model="form.name" maxlength="200" required />
        </div>
        <div v-if="!form.isFolder" class="form-field">
          <label for="ie-type">Type</label>
          <select id="ie-type" v-model.number="form.typeId">
            <option :value="1">Income</option>
            <option :value="2">Expenses</option>
          </select>
        </div>
        <div class="actions">
          <button type="submit" class="primary" :disabled="saving">
            {{ saving ? 'Saving…' : 'Save' }}
          </button>
          <button type="button" :disabled="saving" @click="closeForm">Cancel</button>
        </div>
      </form>
    </div>

    <div class="card">
      <p v-if="loading" class="muted">Loading…</p>
      <table v-else-if="currentItems.length">
        <thead>
          <tr>
            <th>Name</th>
            <th>Type</th>
            <th style="width: 180px">Actions</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="item in currentItems" :key="item.id">
            <td>
              <div v-if="item.isFolder" class="folder-cell">
                <span class="folder-icon">📁</span>
                <button class="folder-link" type="button" @click="openFolder(item)">
                  {{ item.name }}
                </button>
              </div>
              <span v-else>{{ item.name }}</span>
            </td>
            <td>
              <span v-if="item.isFolder" class="muted">—</span>
              <span v-else class="type-badge" :class="`type-${item.typeId}`">
                {{ typeLabel(item.typeId) }}
              </span>
            </td>
            <td>
              <div class="actions">
                <template v-if="item.isFolder">
                  <button
                    class="icon-button"
                    type="button"
                    title="Add element"
                    aria-label="Add element"
                    @click="openCreateElement(item.id)"
                  >
                    ➕
                  </button>
                  <button
                    class="icon-button"
                    type="button"
                    title="Add folder"
                    aria-label="Add folder"
                    @click="openCreateFolder(item.id)"
                  >
                    📁
                  </button>
                </template>
                <button
                  class="icon-button"
                  type="button"
                  title="Edit"
                  aria-label="Edit"
                  @click="openEdit(item)"
                >
                  ✏️
                </button>
                <button
                  class="icon-button danger"
                  type="button"
                  title="Delete"
                  aria-label="Delete"
                  @click="remove(item)"
                >
                  🗑️
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">No items here.</p>
    </div>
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
  cursor: pointer;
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
  gap: 6px;
  padding: 0;
  border: 0;
  background: transparent;
  color: #1f2937;
  cursor: pointer;
  font: inherit;
}

.folder-link:hover {
  color: #2563eb;
  text-decoration: underline;
}

.icon-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 30px;
  height: 30px;
  padding: 0;
  border: 1px solid transparent;
  border-radius: 6px;
  background: transparent;
  color: #4b5563;
  font-size: 1rem;
  line-height: 1;
}

.icon-button:hover {
  background: #f3f4f6;
  border-color: #e5e7eb;
}

.icon-button.danger {
  color: #dc2626;
}

.icon-button.danger:hover {
  background: #fef2f2;
  border-color: #fecaca;
}

.page-action {
  width: 36px;
  height: 36px;
  font-size: 1.1rem;
}

.icon-button.primary {
  background: #2563eb;
  border-color: #2563eb;
  color: #fff;
}

.icon-button.primary:hover {
  background: #1d4ed8;
  border-color: #1d4ed8;
}

.type-badge {
  display: inline-block;
  padding: 2px 8px;
  border-radius: 999px;
  font-size: 0.75rem;
  font-weight: 600;
}

.type-1 {
  background: #dcfce7;
  color: #15803d;
}

.type-2 {
  background: #fee2e2;
  color: #b91c1c;
}
</style>

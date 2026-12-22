<script setup>
import { onMounted, reactive, ref } from 'vue'
import { subdivisionsApi } from '../api/subdivisions'

const items = ref([])
const loading = ref(false)
const error = ref('')

const editingId = ref(null)
const showForm = ref(false)
const saving = ref(false)
const form = reactive({ name: '', description: '' })

async function load() {
  loading.value = true
  error.value = ''
  try {
    items.value = await subdivisionsApi.getAll()
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

function openCreate() {
  editingId.value = null
  form.name = ''
  form.description = ''
  showForm.value = true
}

function openEdit(item) {
  editingId.value = item.id
  form.name = item.name
  form.description = item.description ?? ''
  showForm.value = true
}

function closeForm() {
  showForm.value = false
  editingId.value = null
}

async function save() {
  saving.value = true
  error.value = ''
  const payload = { name: form.name, description: form.description || null }
  try {
    if (editingId.value === null) {
      await subdivisionsApi.create(payload)
    } else {
      await subdivisionsApi.update(editingId.value, payload)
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
  if (!confirm(`Delete "${item.name}"?`)) return
  error.value = ''
  try {
    await subdivisionsApi.remove(item.id)
    await load()
  } catch (e) {
    error.value = e.message
  }
}

onMounted(load)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Подразделения</h1>
      <button class="primary" @click="openCreate">Создать подразделение</button>
    </div>

    <p v-if="error" class="error">{{ error }}</p>

    <div v-if="showForm" class="card" style="margin-bottom: 20px">
      <h2 style="margin-top: 0; font-size: 1.1rem">
        {{ editingId === null ? 'Создать подразделение' : 'Редактировать подразделение' }}
      </h2>
      <form @submit.prevent="save">
        <div class="form-field">
          <label for="name">Name</label>
          <input id="name" v-model="form.name" maxlength="200" required />
        </div>
        <div class="form-field">
          <label for="description">Description</label>
          <textarea id="description" v-model="form.description" maxlength="2000" />
        </div>
        <div class="actions">
          <button type="submit" class="primary" :disabled="saving">
            {{ saving ? 'Saving…' : 'Save' }}
          </button>
          <button type="button" @click="closeForm" :disabled="saving">Cancel</button>
        </div>
      </form>
    </div>

    <div class="card">
      <p v-if="loading" class="muted">Loading…</p>
      <table v-else-if="items.length">
        <thead>
          <tr>
            <th>Name</th>
            <th>Description</th>
            <th>Created</th>
            <th style="width: 160px">Actions</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="item in items" :key="item.id">
            <td>{{ item.name }}</td>
            <td>{{ item.description || '—' }}</td>
            <td>{{ new Date(item.createdAt).toLocaleDateString() }}</td>
            <td>
              <div class="actions">
                <button @click="openEdit(item)">Edit</button>
                <button class="danger" @click="remove(item)">Delete</button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">Подразделений пока нет.</p>
    </div>
  </div>
</template>

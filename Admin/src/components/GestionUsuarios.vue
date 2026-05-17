<script setup>
import { ref, onMounted } from 'vue'
import axios from 'axios'
import { API_BASE_URL } from '../config'

const users = ref([])
const loading = ref(false)
const showModal = ref(false)
const isEditing = ref(false)
const form = ref({ adminUserID: 0, username: '', password: '', nombreCompleto: '', email: '', activo: true })
const errorMsg = ref('')

const fetchUsers = async () => {
  loading.value = true
  try {
    const res = await axios.get(`${API_BASE_URL}/api/adminusers`)
    users.value = res.data
  } catch { }
  loading.value = false
}

onMounted(fetchUsers)

const openCreate = () => {
  isEditing.value = false
  form.value = { adminUserID: 0, username: '', password: '', nombreCompleto: '', email: '', activo: true }
  errorMsg.value = ''
  showModal.value = true
}

const openEdit = (u) => {
  isEditing.value = true
  form.value = { ...u, password: '' }
  errorMsg.value = ''
  showModal.value = true
}

const save = async () => {
  errorMsg.value = ''
  try {
    if (isEditing.value) {
      await axios.put(`${API_BASE_URL}/api/adminusers/${form.value.adminUserID}`, {
        username: form.value.username,
        nombreCompleto: form.value.nombreCompleto,
        email: form.value.email,
        activo: form.value.activo,
        nuevaPassword: form.value.password || null
      })
    } else {
      await axios.post(`${API_BASE_URL}/api/adminusers`, {
        username: form.value.username,
        password: form.value.password,
        nombreCompleto: form.value.nombreCompleto,
        email: form.value.email,
        rol: 'admin'
      })
    }
    showModal.value = false
    fetchUsers()
  } catch (e) {
    errorMsg.value = e.response?.data?.message || 'Error al guardar.'
  }
}

const deleteUser = async (u) => {
  if (!confirm(`¿Eliminar al usuario "${u.username}"?`)) return
  try {
    await axios.delete(`${API_BASE_URL}/api/adminusers/${u.adminUserID}`)
    fetchUsers()
  } catch (e) {
    alert(e.response?.data?.message || 'Error al eliminar.')
  }
}

const formatDate = (d) => d ? new Date(d).toLocaleDateString('es-PE') : '-'
</script>

<template>
  <div class="card">
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:1.5rem;">
      <div>
        <h2 style="margin:0;color:#111827">Gestión de Administradores</h2>
        <p style="margin:4px 0 0;color:#6b7280;font-size:.85rem">Solo tú (superadmin) puedes ver y gestionar esta sección.</p>
      </div>
      <button class="btn btn-primary" style="display:flex;align-items:center;gap:8px;padding:10px 20px;border-radius:8px;" @click="openCreate">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>
        Nuevo Administrador
      </button>
    </div>

    <div v-if="loading" style="text-align:center;padding:2rem;color:#6b7280">Cargando...</div>

    <table v-else style="width:100%;border-collapse:collapse;font-size:.9rem">
      <thead>
        <tr style="background:#f9fafb">
          <th style="padding:10px 12px;text-align:left;color:#6b7280;font-size:.75rem;text-transform:uppercase;font-weight:700;border-bottom:1px solid #e5e7eb">Usuario</th>
          <th style="padding:10px 12px;text-align:left;color:#6b7280;font-size:.75rem;text-transform:uppercase;font-weight:700;border-bottom:1px solid #e5e7eb">Nombre</th>
          <th style="padding:10px 12px;text-align:left;color:#6b7280;font-size:.75rem;text-transform:uppercase;font-weight:700;border-bottom:1px solid #e5e7eb">Email</th>
          <th style="padding:10px 12px;text-align:left;color:#6b7280;font-size:.75rem;text-transform:uppercase;font-weight:700;border-bottom:1px solid #e5e7eb">Rol</th>
          <th style="padding:10px 12px;text-align:left;color:#6b7280;font-size:.75rem;text-transform:uppercase;font-weight:700;border-bottom:1px solid #e5e7eb">Estado</th>
          <th style="padding:10px 12px;text-align:left;color:#6b7280;font-size:.75rem;text-transform:uppercase;font-weight:700;border-bottom:1px solid #e5e7eb">Creado</th>
          <th style="padding:10px 12px;border-bottom:1px solid #e5e7eb"></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="u in users" :key="u.adminUserID" style="border-bottom:1px solid #f3f4f6;transition:background .15s" onmouseover="this.style.background='#f9fafb'" onmouseout="this.style.background='transparent'">
          <td style="padding:12px;font-weight:700;color:#111827">{{ u.username }}</td>
          <td style="padding:12px;color:#374151">{{ u.nombreCompleto }}</td>
          <td style="padding:12px;color:#6b7280">{{ u.email || '-' }}</td>
          <td style="padding:12px">
            <span :style="{background: u.rol==='superadmin'?'#fef3c7':'#eff6ff', color: u.rol==='superadmin'?'#b45309':'#1d4ed8', padding:'2px 10px', borderRadius:'9999px', fontSize:'.75rem', fontWeight:'700'}">
              {{ u.rol === 'superadmin' ? 'SUPERADMIN' : 'Admin' }}
            </span>
          </td>
          <td style="padding:12px">
            <span :style="{background: u.activo?'#f0fdf4':'#fef2f2', color: u.activo?'#16a34a':'#dc2626', padding:'2px 10px', borderRadius:'9999px', fontSize:'.75rem', fontWeight:'700'}">
              {{ u.activo ? 'Activo' : 'Inactivo' }}
            </span>
          </td>
          <td style="padding:12px;color:#9ca3af;font-size:.8rem">{{ formatDate(u.creadoEn) }}</td>
          <td style="padding:12px">
            <div v-if="u.rol !== 'superadmin'" style="display:flex;gap:8px">
              <button class="btn" style="padding:6px 12px;background:#eff6ff;color:#1d4ed8;border-radius:6px;font-size:.8rem;font-weight:600;" @click="openEdit(u)">Editar</button>
              <button class="btn" style="padding:6px 12px;background:#fef2f2;color:#dc2626;border-radius:6px;font-size:.8rem;font-weight:600;" @click="deleteUser(u)">Eliminar</button>
            </div>
            <span v-else style="color:#d1d5db;font-size:.75rem;font-style:italic">Protegido</span>
          </td>
        </tr>
      </tbody>
    </table>

    <!-- Modal Crear/Editar -->
    <div v-if="showModal" style="position:fixed;inset:0;background:rgba(0,0,0,.4);backdrop-filter:blur(4px);display:flex;align-items:center;justify-content:center;z-index:3000;" @click.self="showModal=false">
      <div class="card" style="width:460px;border-radius:20px;padding:28px;box-shadow:0 25px 50px rgba(0,0,0,.2)">
        <h3 style="margin:0 0 1.5rem;color:#111827;font-size:1.2rem">{{ isEditing ? 'Editar Administrador' : 'Nuevo Administrador' }}</h3>

        <div style="display:flex;flex-direction:column;gap:1rem">
          <div>
            <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Usuario</label>
            <input v-model="form.username" type="text" placeholder="ej: fvalero" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-family:inherit;font-size:.9rem">
          </div>
          <div>
            <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Nombre Completo</label>
            <input v-model="form.nombreCompleto" type="text" placeholder="Lic. Francisca Valero" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-family:inherit;font-size:.9rem">
          </div>
          <div>
            <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Email</label>
            <input v-model="form.email" type="email" placeholder="correo@bve.com" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-family:inherit;font-size:.9rem">
          </div>
          <div>
            <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">{{ isEditing ? 'Nueva Contraseña (dejar vacío para no cambiar)' : 'Contraseña' }}</label>
            <input v-model="form.password" type="password" placeholder="••••••••" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-family:inherit;font-size:.9rem">
          </div>
          <div v-if="isEditing" style="display:flex;align-items:center;gap:10px">
            <input v-model="form.activo" type="checkbox" id="chkActivo" style="width:16px;height:16px;cursor:pointer">
            <label for="chkActivo" style="font-size:.9rem;color:#374151;cursor:pointer">Usuario activo</label>
          </div>
          <p v-if="errorMsg" style="color:#dc2626;font-size:.85rem;margin:0;font-weight:600">{{ errorMsg }}</p>
        </div>

        <div style="display:flex;gap:10px;margin-top:1.5rem">
          <button class="btn" style="flex:1;padding:10px;background:transparent;color:#6b7280;border:1px solid #e5e7eb;border-radius:8px;font-weight:600" @click="showModal=false">Cancelar</button>
          <button class="btn btn-primary" style="flex:1;padding:10px;border-radius:8px;font-weight:700" @click="save">{{ isEditing ? 'Guardar cambios' : 'Crear administrador' }}</button>
        </div>
      </div>
    </div>
  </div>
</template>

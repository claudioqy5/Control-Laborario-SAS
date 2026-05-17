<script setup>
import { ref, onMounted } from 'vue'
import axios from 'axios'
import { API_BASE_URL } from '../config'

const labs = ref([])
const allEquipos = ref([])
const unassignedEquipos = ref([])
const allAdmins = ref([])
const loading = ref(false)
const showModal = ref(false)
const isEditing = ref(false)
const selectedLab = ref(null)
const errorMsg = ref('')
const form = ref({ laboratorioID: 0, nombre: '', descripcion: '', activo: true })

const fetchAll = async () => {
  loading.value = true
  const [labRes, eqRes, admRes] = await Promise.all([
    axios.get(`${API_BASE_URL}/api/laboratorios`),
    axios.get(`${API_BASE_URL}/api/laboratorios/equipos-sin-asignar`),
    axios.get(`${API_BASE_URL}/api/adminusers`)
  ])
  labs.value = labRes.data
  unassignedEquipos.value = eqRes.data
  allAdmins.value = admRes.data.filter(u => u.rol !== 'superadmin')
  loading.value = false
}
onMounted(fetchAll)

const openCreate = () => {
  isEditing.value = false
  form.value = { laboratorioID: 0, nombre: '', descripcion: '', activo: true }
  errorMsg.value = ''
  showModal.value = true
}
const openEdit = (lab) => {
  isEditing.value = true
  form.value = { laboratorioID: lab.laboratorioID, nombre: lab.nombre, descripcion: lab.descripcion, activo: lab.activo }
  errorMsg.value = ''
  showModal.value = true
}
const save = async () => {
  errorMsg.value = ''
  try {
    if (isEditing.value) {
      await axios.put(`${API_BASE_URL}/api/laboratorios/${form.value.laboratorioID}`, form.value)
    } else {
      await axios.post(`${API_BASE_URL}/api/laboratorios`, form.value)
    }
    showModal.value = false
    fetchAll()
  } catch (e) { errorMsg.value = e.response?.data?.message || 'Error al guardar.' }
}
const deleteLab = async (lab) => {
  if (!confirm(`¿Eliminar el laboratorio "${lab.nombre}"? Los equipos y alumnos quedarán sin asignar.`)) return
  await axios.delete(`${API_BASE_URL}/api/laboratorios/${lab.laboratorioID}`)
  fetchAll()
}

// Asignación de equipos
const openDetail = async (lab) => {
  selectedLab.value = lab
  const res = await axios.get(`${API_BASE_URL}/api/laboratorios/${lab.laboratorioID}/equipos`)
  selectedLab.value = { ...lab, equipos: res.data }
  const eqRes = await axios.get(`${API_BASE_URL}/api/laboratorios/equipos-sin-asignar`)
  unassignedEquipos.value = eqRes.data
}
const assignEquipo = async (equipoId) => {
  await axios.post(`${API_BASE_URL}/api/laboratorios/${selectedLab.value.laboratorioID}/assign-equipo`, { equipoId })
  openDetail(selectedLab.value)
  fetchAll()
}
const removeEquipo = async (equipoId) => {
  await axios.post(`${API_BASE_URL}/api/laboratorios/${selectedLab.value.laboratorioID}/remove-equipo`, { equipoId })
  openDetail(selectedLab.value)
  fetchAll()
}

// Asignar admin a laboratorio
const assignAdmin = async (adminId, labId) => {
  await axios.put(`${API_BASE_URL}/api/adminusers/${adminId}`, {
    ...allAdmins.value.find(a => a.adminUserID === adminId),
    laboratorioID: labId || null,
    nuevaPassword: null
  })
  fetchAll()
}

// === GRID BUILDER ===
const showMapaModal = ref(false)
const mapaLabTarget = ref(null) // laboratorio al que se le crea el mapa
const mapaForm = ref({ nombre: '', filas: 4, columnas: 6 })
const gridSlots = ref([]) // array de { slot, tipo: 'equipo'|'vacio' }
const mapaStep = ref(1) // 1=configurar, 2=diseñar

const openMapaBuilder = (lab) => {
  mapaLabTarget.value = lab
  mapaForm.value = { nombre: `Mapa ${lab.nombre}`, filas: 4, columnas: 6 }
  gridSlots.value = []
  mapaStep.value = 1
  showMapaModal.value = true
}

const initGrid = () => {
  const total = mapaForm.value.filas * mapaForm.value.columnas
  gridSlots.value = Array.from({ length: total }, (_, i) => ({ slot: i, tipo: 'equipo' }))
  mapaStep.value = 2
}

const toggleSlot = (index) => {
  gridSlots.value[index].tipo = gridSlots.value[index].tipo === 'equipo' ? 'vacio' : 'equipo'
}

const saveMapaAndAssign = async () => {
  if (!mapaForm.value.nombre.trim()) { alert('Ingresa un nombre para el mapa.'); return }
  try {
    const layoutJson = JSON.stringify(gridSlots.value)
    const res = await axios.post(`${API_BASE_URL}/api/mapas`, {
      nombre: mapaForm.value.nombre,
      filas: mapaForm.value.filas,
      columnas: mapaForm.value.columnas,
      layoutJson
    })
    const mapaId = res.data.mapaID
    await axios.post(`${API_BASE_URL}/api/mapas/${mapaId}/assign-laboratorio/${mapaLabTarget.value.laboratorioID}`)
    showMapaModal.value = false
    fetchAll()
    alert(`Mapa "${mapaForm.value.nombre}" creado y asignado a ${mapaLabTarget.value.nombre}.`)
  } catch (e) { alert(e.response?.data?.message || 'Error al guardar el mapa.') }
}
</script>

<template>
  <div class="card">
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:1.5rem;">
      <div>
        <h2 style="margin:0;color:#111827">Gestión de Laboratorios</h2>
        <p style="margin:4px 0 0;color:#6b7280;font-size:.85rem">Crea laboratorios y asigna equipos y administradores a cada uno.</p>
      </div>
      <button class="btn btn-primary" style="display:flex;align-items:center;gap:8px;padding:10px 20px;border-radius:8px" @click="openCreate">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>
        Nuevo Laboratorio
      </button>
    </div>

    <div v-if="loading" style="text-align:center;padding:2rem;color:#6b7280">Cargando...</div>

    <div v-else style="display:grid;grid-template-columns:repeat(auto-fill,minmax(340px,1fr));gap:1rem">
      <div v-for="lab in labs" :key="lab.laboratorioID"
           style="border:1px solid #e5e7eb;border-radius:12px;padding:1.25rem;background:#fafafa;transition:box-shadow .2s"
           onmouseover="this.style.boxShadow='0 4px 12px rgba(0,0,0,.08)'"
           onmouseout="this.style.boxShadow='none'">
        <div style="display:flex;justify-content:space-between;align-items:flex-start;margin-bottom:.75rem">
          <div>
            <h3 style="margin:0;color:#111827;font-size:1rem">{{ lab.nombre }}</h3>
            <p style="margin:4px 0 0;color:#6b7280;font-size:.8rem">{{ lab.descripcion || 'Sin descripción' }}</p>
          </div>
          <span :style="{background:lab.activo?'#f0fdf4':'#fef2f2',color:lab.activo?'#16a34a':'#dc2626',padding:'2px 10px',borderRadius:'9999px',fontSize:'.7rem',fontWeight:'700'}">
            {{ lab.activo ? 'Activo' : 'Inactivo' }}
          </span>
        </div>
        <div style="display:grid;grid-template-columns:repeat(3,1fr);gap:.5rem;margin-bottom:1rem">
          <div style="background:#eff6ff;border-radius:8px;padding:.5rem;text-align:center">
            <div style="font-size:1.25rem;font-weight:800;color:#1d4ed8">{{ lab.totalEquipos }}</div>
            <div style="font-size:.7rem;color:#6b7280;font-weight:600">Equipos</div>
          </div>
          <div style="background:#f0fdf4;border-radius:8px;padding:.5rem;text-align:center">
            <div style="font-size:1.25rem;font-weight:800;color:#16a34a">{{ lab.totalAlumnos }}</div>
            <div style="font-size:.7rem;color:#6b7280;font-weight:600">Alumnos</div>
          </div>
          <div style="background:#fefce8;border-radius:8px;padding:.5rem;text-align:center">
            <div style="font-size:1.25rem;font-weight:800;color:#ca8a04">{{ lab.totalAdmins }}</div>
            <div style="font-size:.7rem;color:#6b7280;font-weight:600">Admins</div>
          </div>
        </div>

        <!-- Asignar administrador -->
        <div style="margin-bottom:.75rem">
          <label style="font-size:.7rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:4px">Administrador Asignado</label>
          <select @change="e => assignAdmin(parseInt(e.target.value.split('|')[0]), lab.laboratorioID)"
            style="width:100%;padding:7px 10px;border:1px solid #e5e7eb;border-radius:8px;font-size:.85rem;background:white;color:#111827">
            <option value="">Sin administrador</option>
            <option v-for="admin in allAdmins" :key="admin.adminUserID"
              :value="`${admin.adminUserID}|${admin.laboratorioID}`"
              :selected="admin.laboratorioID === lab.laboratorioID">
              {{ admin.nombreCompleto }} ({{ admin.username }})
            </option>
          </select>
        </div>

        <div style="display:flex;gap:8px;flex-wrap:wrap">
          <button class="btn" style="flex:1;min-width:100px;padding:8px;background:#eff6ff;color:#1d4ed8;border-radius:8px;font-size:.8rem;font-weight:700" @click="openDetail(lab)">Equipos</button>
          <button class="btn" style="flex:1;min-width:100px;padding:8px;background:#f0fdf4;color:#16a34a;border-radius:8px;font-size:.8rem;font-weight:700" @click="openMapaBuilder(lab)">🗺 Mapa</button>
          <button class="btn" style="padding:8px 10px;background:#f9fafb;color:#374151;border-radius:8px;font-size:.8rem;font-weight:600;border:1px solid #e5e7eb" @click="openEdit(lab)">Editar</button>
          <button class="btn" style="padding:8px 10px;background:#fef2f2;color:#dc2626;border-radius:8px;font-size:.8rem;font-weight:600" @click="deleteLab(lab)">Eliminar</button>
        </div>
      </div>

      <!-- Equipos sin asignar -->
      <div v-if="unassignedEquipos.length > 0" style="border:2px dashed #e5e7eb;border-radius:12px;padding:1.25rem;background:#f9fafb">
        <h3 style="margin:0 0 .75rem;color:#9ca3af;font-size:.9rem;font-weight:700;text-transform:uppercase">Sin Asignar ({{ unassignedEquipos.length }})</h3>
        <div v-for="eq in unassignedEquipos" :key="eq.equipoID" style="font-size:.85rem;color:#374151;padding:4px 0;border-bottom:1px solid #f3f4f6">
          {{ eq.nombreRed }}
        </div>
      </div>
    </div>

    <!-- Modal detalle de laboratorio (equipos) -->
    <div v-if="selectedLab" style="position:fixed;inset:0;background:rgba(0,0,0,.4);backdrop-filter:blur(4px);display:flex;align-items:center;justify-content:center;z-index:3000" @click.self="selectedLab=null">
      <div class="card" style="width:520px;max-height:80vh;overflow-y:auto;border-radius:20px;padding:24px">
        <h3 style="margin:0 0 1rem;color:#111827">Equipos — {{ selectedLab.nombre }}</h3>
        <div style="display:grid;grid-template-columns:1fr 1fr;gap:1rem">
          <div>
            <p style="font-size:.75rem;font-weight:700;color:#6b7280;text-transform:uppercase;margin-bottom:.5rem">Asignados ({{ selectedLab.equipos?.length || 0 }})</p>
            <div v-for="eq in selectedLab.equipos" :key="eq.equipoID" style="display:flex;justify-content:space-between;align-items:center;padding:8px 10px;background:#f0fdf4;border-radius:8px;margin-bottom:6px">
              <span style="font-size:.85rem;font-weight:600;color:#111827">{{ eq.nombreRed }}</span>
              <button @click="removeEquipo(eq.equipoID)" style="background:#fef2f2;color:#dc2626;border:none;padding:3px 8px;border-radius:6px;font-size:.75rem;font-weight:700;cursor:pointer">Quitar</button>
            </div>
          </div>
          <div>
            <p style="font-size:.75rem;font-weight:700;color:#6b7280;text-transform:uppercase;margin-bottom:.5rem">Sin asignar ({{ unassignedEquipos.length }})</p>
            <div v-if="unassignedEquipos.length === 0" style="color:#9ca3af;font-size:.85rem">Todos los equipos están asignados.</div>
            <div v-for="eq in unassignedEquipos" :key="eq.equipoID" style="display:flex;justify-content:space-between;align-items:center;padding:8px 10px;background:#f9fafb;border-radius:8px;margin-bottom:6px;border:1px solid #e5e7eb">
              <span style="font-size:.85rem;font-weight:600;color:#374151">{{ eq.nombreRed }}</span>
              <button @click="assignEquipo(eq.equipoID)" style="background:#eff6ff;color:#1d4ed8;border:none;padding:3px 8px;border-radius:6px;font-size:.75rem;font-weight:700;cursor:pointer">Asignar</button>
            </div>
          </div>
        </div>
        <button class="btn" style="margin-top:1rem;width:100%;padding:10px;background:transparent;color:#6b7280;border:1px solid #e5e7eb;border-radius:8px;font-weight:600" @click="selectedLab=null">Cerrar</button>
      </div>
    </div>

    <!-- Modal Crear/Editar -->
    <div v-if="showModal" style="position:fixed;inset:0;background:rgba(0,0,0,.4);backdrop-filter:blur(4px);display:flex;align-items:center;justify-content:center;z-index:3000" @click.self="showModal=false">
      <div class="card" style="width:420px;border-radius:20px;padding:28px">
        <h3 style="margin:0 0 1.5rem;color:#111827">{{ isEditing ? 'Editar Laboratorio' : 'Nuevo Laboratorio' }}</h3>
        <div style="display:flex;flex-direction:column;gap:1rem">
          <div>
            <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Nombre</label>
            <input v-model="form.nombre" type="text" placeholder="ej: Biblioteca de Medicina" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-size:.9rem;font-family:inherit">
          </div>
          <div>
            <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Descripción</label>
            <input v-model="form.descripcion" type="text" placeholder="Facultad de Medicina Humana - URP" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-size:.9rem;font-family:inherit">
          </div>
          <div v-if="isEditing" style="display:flex;align-items:center;gap:10px">
            <input v-model="form.activo" type="checkbox" id="chkLab" style="width:16px;height:16px">
            <label for="chkLab" style="font-size:.9rem;color:#374151;cursor:pointer">Laboratorio activo</label>
          </div>
          <p v-if="errorMsg" style="color:#dc2626;font-size:.85rem;margin:0;font-weight:600">{{ errorMsg }}</p>
        </div>
        <div style="display:flex;gap:10px;margin-top:1.5rem">
          <button class="btn" style="flex:1;padding:10px;background:transparent;color:#6b7280;border:1px solid #e5e7eb;border-radius:8px;font-weight:600" @click="showModal=false">Cancelar</button>
          <button class="btn btn-primary" style="flex:1;padding:10px;border-radius:8px;font-weight:700" @click="save">{{ isEditing ? 'Guardar' : 'Crear' }}</button>
        </div>
      </div>
    </div>

    <!-- Modal Grid Builder -->
    <div v-if="showMapaModal" style="position:fixed;inset:0;background:rgba(0,0,0,.5);backdrop-filter:blur(4px);display:flex;align-items:center;justify-content:center;z-index:4000;padding:1rem" @click.self="showMapaModal=false">
      <div class="card" style="width:min(700px,95vw);max-height:90vh;overflow-y:auto;border-radius:20px;padding:28px">

        <!-- Paso 1: Configurar dimensiones -->
        <div v-if="mapaStep === 1">
          <h3 style="margin:0 0 .5rem;color:#111827">🗺 Crear Mapa para {{ mapaLabTarget?.nombre }}</h3>
          <p style="color:#6b7280;font-size:.85rem;margin:0 0 1.5rem">Define el nombre y las dimensiones del mapa (como crear una tabla en Word).</p>
          <div style="display:flex;flex-direction:column;gap:1rem">
            <div>
              <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Nombre del mapa</label>
              <input v-model="mapaForm.nombre" type="text" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-size:.9rem;font-family:inherit">
            </div>
            <div style="display:grid;grid-template-columns:1fr 1fr;gap:1rem">
              <div>
                <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Filas (1-12)</label>
                <input v-model.number="mapaForm.filas" type="number" min="1" max="12" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-size:.9rem;font-family:inherit">
              </div>
              <div>
                <label style="font-size:.75rem;font-weight:700;color:#374151;text-transform:uppercase;display:block;margin-bottom:5px">Columnas (1-15)</label>
                <input v-model.number="mapaForm.columnas" type="number" min="1" max="15" style="width:100%;box-sizing:border-box;padding:10px 14px;border:1px solid #e5e7eb;border-radius:8px;font-size:.9rem;font-family:inherit">
              </div>
            </div>
          </div>
          <div style="display:flex;gap:10px;margin-top:1.5rem">
            <button class="btn" style="flex:1;padding:10px;background:transparent;color:#6b7280;border:1px solid #e5e7eb;border-radius:8px;font-weight:600" @click="showMapaModal=false">Cancelar</button>
            <button class="btn btn-primary" style="flex:1;padding:10px;border-radius:8px;font-weight:700" @click="initGrid">Siguiente → Diseñar</button>
          </div>
        </div>

        <!-- Paso 2: Diseñar el mapa (clic para toggle) -->
        <div v-else>
          <h3 style="margin:0 0 .25rem;color:#111827">Diseña el croquis</h3>
          <p style="color:#6b7280;font-size:.82rem;margin:0 0 1rem">Haz clic en cada celda para marcarla como <strong style="color:#1d4ed8">estación</strong> (azul) o <strong style="color:#9ca3af">espacio vacío</strong> (gris). Las estaciones son donde van las computadoras.</p>

          <div :style="{ display:'grid', gridTemplateColumns:`repeat(${mapaForm.columnas}, 1fr)`, gap:'6px', marginBottom:'1.25rem' }">
            <div v-for="(slot, i) in gridSlots" :key="i"
              @click="toggleSlot(i)"
              :style="{
                height:'52px', borderRadius:'8px', cursor:'pointer',
                border: slot.tipo==='equipo' ? '2px solid #3b82f6' : '2px dashed #d1d5db',
                background: slot.tipo==='equipo' ? '#eff6ff' : '#f9fafb',
                display:'flex', alignItems:'center', justifyContent:'center',
                fontSize:'.65rem', fontWeight:'700',
                color: slot.tipo==='equipo' ? '#1d4ed8' : '#d1d5db',
                transition:'all .15s'
              }">
              {{ slot.tipo === 'equipo' ? '🖥' : '' }}
            </div>
          </div>

          <div style="display:flex;align-items:center;gap:1.5rem;margin-bottom:1.25rem;font-size:.82rem;color:#6b7280">
            <span><span style="display:inline-block;width:14px;height:14px;background:#eff6ff;border:2px solid #3b82f6;border-radius:3px;vertical-align:middle;margin-right:4px"></span> Estación ({{ gridSlots.filter(s=>s.tipo==='equipo').length }})</span>
            <span><span style="display:inline-block;width:14px;height:14px;background:#f9fafb;border:2px dashed #d1d5db;border-radius:3px;vertical-align:middle;margin-right:4px"></span> Espacio vacío ({{ gridSlots.filter(s=>s.tipo==='vacio').length }})</span>
          </div>

          <div style="display:flex;gap:10px">
            <button class="btn" style="padding:10px 16px;background:transparent;color:#6b7280;border:1px solid #e5e7eb;border-radius:8px;font-weight:600" @click="mapaStep=1">← Atrás</button>
            <button class="btn btn-primary" style="flex:1;padding:10px;border-radius:8px;font-weight:700" @click="saveMapaAndAssign">Guardar y Asignar Mapa</button>
          </div>
        </div>

      </div>
    </div>
  </div>
</template>

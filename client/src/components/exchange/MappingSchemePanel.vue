<script setup lang="ts">
import { ref, computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useExchangeContext } from '@/composables/useExchangeContext'
import PanelHeaderBar from '@/components/common/PanelHeaderBar.vue'
import { useMappingSchemeQuery, useRecognitionMutations } from '@/queries/exchange.queries'
import ErrorAlert from '@/components/common/ErrorAlert.vue'
import { useTheme } from '@/composables/useTheme'
import UnsavedChangesBar from '@/components/common/UnsavedChangesBar.vue'
import EctsAmountDialog from '@/components/common/EctsAmountDialog.vue'
import DocTableGrid from '@/components/exchange/DocTableGrid.vue'
import CourseUrlLink from '@/components/common/CourseUrlLink.vue'
import type { HomeSlotResponse, SlotMode } from '@/types/learningAgreement.types'
import type { MappingSchemeEntryResponse } from '@/types/mappingScheme.types'
import { slotMode } from '@/utils/slotMode'
import { documentStatus } from '@/utils/documentStatus'
import { slotDisplayName, slotCodeLabel } from '@/utils/slotDisplay'
import { ectsIndicatorColor } from '@/utils/ectsIndicator'
import { useDragAutoScroll } from '@/utils/dragAutoScroll'
import { DOC_TABLE_SEMESTERS, DOC_TABLE_MODE_OUTLINE_COLOR } from '@/utils/docTable'

const props = defineProps<{
  exchangeId: string
  homeProfileName: string
}>()

const { t, locale } = useI18n()
const { learningAgreement, recognition, recognitionQuery } = useExchangeContext()
const mappingSchemeQuery = useMappingSchemeQuery(() => props.exchangeId)
const mutations = useRecognitionMutations(() => props.exchangeId)
const mappingScheme = mappingSchemeQuery.data
const { theme } = useTheme()
useDragAutoScroll()

const loading = computed(() => recognitionQuery.isPending.value || mappingSchemeQuery.isPending.value)
const loadError = computed(() => recognitionQuery.error.value ?? mappingSchemeQuery.error.value)
const saving = computed(() => mutations.saveMappingScheme.isPending.value)

const SEMESTERS = DOC_TABLE_SEMESTERS
const modes: SlotMode[] = [slotMode.AtHome]
const modeOutlineColor = DOC_TABLE_MODE_OUTLINE_COLOR

// Editable working copy: placements (slot, ECTS) and each course's status.
const localEntries = ref<MappingSchemeEntryResponse[]>([])

const learningAgreementModeBySlot = computed(() => {
  const m = new Map<number, SlotMode>()
  for (const e of learningAgreement.value?.entries ?? []) {
    if (!e.isDeleted) m.set(e.homeSlotId, e.mode)
  }
  return m
})

function rebuildLocal() {
  localEntries.value = (mappingScheme.value?.entries ?? []).map((e) => ({ ...e }))
}

const isActive = computed(() => recognition.value?.isStarted ?? false)
// Approved results are locked until the coordinator sends them back to draft.
const isLocked = computed(() => recognition.value?.status === documentStatus.Approved)

const isDirty = computed(() => {
  const server = mappingScheme.value?.entries ?? []
  if (server.length !== localEntries.value.length) return true
  const byId = new Map(server.map((e) => [e.id, e]))
  return localEntries.value.some((e) => {
    const s = byId.get(e.id)
    if (!s) return true
    return (
      s.homeSlotId !== e.homeSlotId ||
      s.awardedEcts !== e.awardedEcts ||
      (s.enrollmentStatus ?? '') !== (e.enrollmentStatus ?? '')
    )
  })
})

function slotsForSemester(sem: number): HomeSlotResponse[] {
  return (learningAgreement.value?.slots ?? [])
    .filter((s) => s.semester === sem)
    .sort((a, b) => a.slotPosition - b.slotPosition)
}

function entriesForSlot(slotId: number): MappingSchemeEntryResponse[] {
  return localEntries.value.filter((e) => e.homeSlotId === slotId)
}

function mappedEcts(slot: HomeSlotResponse): number {
  return (
    Math.round(
      entriesForSlot(slot.id)
        .filter((e) => e.enrollmentStatus !== 'NotPassed')
        .reduce((sum, e) => sum + e.awardedEcts, 0) * 10,
    ) / 10
  )
}

function ectsLabel(slot: HomeSlotResponse): string {
  return entriesForSlot(slot.id).length === 0 ? '' : `${mappedEcts(slot)}/${slot.ects}`
}

function ectsColor(slot: HomeSlotResponse): string {
  if (entriesForSlot(slot.id).length === 0) return 'transparent'
  return ectsIndicatorColor(mappedEcts(slot), slot.ects, theme.value === 'light')
}

// Drag & drop — drops open a dialog to choose how many ECTS move to the target slot.
const draggingId = ref<number | null>(null)
const dragOverSlotId = ref<number | null>(null)
const isDragging = computed(() => draggingId.value !== null)

let tempId = -1
function round1(n: number): number {
  return Math.round(n * 10) / 10
}

const pendingTransfer = ref<{ entryId: number; toSlotId: number; max: number } | null>(null)
const transferEcts = ref(0)
const transferSource = computed(() =>
  pendingTransfer.value
    ? (localEntries.value.find((e) => e.id === pendingTransfer.value!.entryId) ?? null)
    : null,
)

function onDragStart(entry: MappingSchemeEntryResponse) {
  if (isLocked.value) return
  draggingId.value = entry.id
}
function onDragOver(event: DragEvent) {
  event.preventDefault()
}
function onDrop(slot: HomeSlotResponse) {
  dragOverSlotId.value = null
  const id = draggingId.value
  draggingId.value = null
  if (id === null) return
  const entry = localEntries.value.find((e) => e.id === id)
  if (!entry || entry.homeSlotId === slot.id || entry.awardedEcts <= 0) return
  pendingTransfer.value = { entryId: entry.id, toSlotId: slot.id, max: entry.awardedEcts }
  transferEcts.value = entry.awardedEcts
}

function confirmTransfer() {
  const p = pendingTransfer.value
  if (!p) return
  pendingTransfer.value = null
  const amount = round1(Math.min(Math.max(transferEcts.value, 0), p.max))
  if (amount <= 0) return

  const source = localEntries.value.find((e) => e.id === p.entryId)
  if (!source) return
  const target = localEntries.value.find(
    (e) =>
      e.id !== source.id &&
      e.homeSlotId === p.toSlotId &&
      e.partnerCourseId === source.partnerCourseId,
  )

  if (amount >= source.awardedEcts) {
    if (target) {
      target.awardedEcts = round1(target.awardedEcts + source.awardedEcts)
      localEntries.value = localEntries.value.filter((e) => e.id !== source.id)
    } else {
      source.homeSlotId = p.toSlotId
    }
  } else {
    source.awardedEcts = round1(source.awardedEcts - amount)
    if (target) {
      target.awardedEcts = round1(target.awardedEcts + amount)
    } else {
      localEntries.value.push({ ...source, id: tempId--, homeSlotId: p.toSlotId, awardedEcts: amount })
    }
  }
}

function cancelTransfer() {
  pendingTransfer.value = null
}

function cellStyle(slot: HomeSlotResponse): Record<string, string> {
  const bg = slot.color

  if (dragOverSlotId.value === slot.id) {
    return {
      backgroundColor: 'color-mix(in srgb, var(--color-primary) 20%, transparent)',
      outline: '2px dashed var(--color-primary)',
      outlineOffset: '-2px',
      cursor: 'copy',
    }
  }
  if (isDragging.value) {
    return {
      backgroundColor: bg,
      outline: '2px dashed var(--color-primary)',
      outlineOffset: '-2px',
      cursor: 'copy',
    }
  }

  const hasEntries = entriesForSlot(slot.id).length > 0
  const mode: SlotMode | undefined = hasEntries ? slotMode.AtExchange : learningAgreementModeBySlot.value.get(slot.id)
  const showOutline = mode === slotMode.AtHome
  const outline = showOutline ? `3px solid ${modeOutlineColor.AtHome}` : '1px solid var(--doc-border)'
  return {
    backgroundColor: bg,
    outline,
    outlineOffset: showOutline ? '-3px' : '-1px',
  }
}

function isNotPassed(entry: MappingSchemeEntryResponse): boolean {
  return entry.enrollmentStatus === 'NotPassed'
}
function entriesForCourse(partnerCourseId: number): MappingSchemeEntryResponse[] {
  return localEntries.value.filter((e) => e.partnerCourseId === partnerCourseId)
}
function markNotPassed(entry: MappingSchemeEntryResponse) {
  if (isLocked.value) return
  for (const e of entriesForCourse(entry.partnerCourseId)) e.enrollmentStatus = 'NotPassed'
}
function onItemClick(entry: MappingSchemeEntryResponse) {
  if (isLocked.value) return
  if (isNotPassed(entry)) {
    for (const e of entriesForCourse(entry.partnerCourseId)) e.enrollmentStatus = 'Passed'
  }
}


function save() {
  // A status belongs to the course (one result), so send each changed course once.
  const saved = new Map((mappingScheme.value?.entries ?? []).map((e) => [e.partnerCourseId, e.enrollmentStatus ?? null]))
  const statuses = new Map<number, string | null>()
  for (const e of localEntries.value) {
    if ((saved.get(e.partnerCourseId) ?? null) !== (e.enrollmentStatus ?? null)) statuses.set(e.partnerCourseId, e.enrollmentStatus ?? null)
  }
  mutations.saveMappingScheme.mutate({
    entries: localEntries.value.map((e) => ({
      id: e.id,
      homeSlotId: e.homeSlotId,
      partnerCourseId: e.partnerCourseId,
      awardedEcts: e.awardedEcts,
    })),
    statuses: [...statuses].map(([partnerCourseId, enrollmentStatus]) => ({ partnerCourseId, enrollmentStatus })),
  })
}

function discard() {
  rebuildLocal()
}

// Saved data replaces the local copy (after load and after each save).
watch(mappingScheme, rebuildLocal, { immediate: true })
</script>

<template>
  <div>
    <div v-if="loading" class="space-y-3">
      <div v-for="i in 3" :key="i" class="h-14 animate-pulse rounded bg-primary/20"></div>
    </div>

    <ErrorAlert v-else-if="loadError" :error="loadError" @retry="recognitionQuery.refetch(); mappingSchemeQuery.refetch()" />

    <template v-else>
      <PanelHeaderBar :home-profile-name="homeProfileName" />

      <!-- Phase 1: not yet available -->
      <div
        v-if="!isActive"
        class="rounded-xl border border-primary/20 bg-dark-2 p-8 text-center text-light/60"
      >
        {{ t('mappingScheme.lockedPhase1') }}
      </div>

      <template v-else>
      <p class="mb-3 text-xs text-light/60">{{ isLocked ? t('mappingScheme.lockedApproved') : t('mappingScheme.dragHint') }}</p>

      <UnsavedChangesBar v-if="isDirty" :saving="saving" @save="save" @discard="discard" />

      <DocTableGrid>
        <tr v-for="sem in SEMESTERS" :key="sem" :style="{ height: sem === 4 ? '50px' : '90px' }">
          <th scope="row" class="ms-sem">{{ sem }}</th>
          <td
            v-for="slot in slotsForSemester(sem)"
            :key="slot.id"
            :colspan="slot.ects"
            class="ms-slot-cell"
            :style="cellStyle(slot)"
            @dragover="onDragOver($event)"
            @dragenter="dragOverSlotId = slot.id"
            @dragleave="dragOverSlotId = null"
            @drop="onDrop(slot)"
          >
            <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 4px;">
              <div style="min-width: 0;">
                <div class="ms-cell-name">{{ slotDisplayName(slot, locale) }}</div>
                <div class="ms-cell-code">{{ slotCodeLabel(slot) }}</div>
              </div>
              <span
                v-if="ectsLabel(slot)"
                style="display: inline-block; font-size: 10px; padding: 1px 4px; border-radius: 2px; font-weight: 700; white-space: nowrap; flex-shrink: 0;"
                :style="{
                  color: ectsColor(slot),
                  border: `1px solid ${ectsColor(slot)}`,
                  background: theme === 'light' ? `${ectsColor(slot)}18` : 'rgba(255,255,255,0.08)',
                }"
              >
                {{ ectsLabel(slot) }}
              </span>
            </div>

            <div
              v-for="entry in entriesForSlot(slot.id)"
              :key="entry.id"
              class="ms-mapping-item"
              :class="{ 'ms-mapping-notpassed': isNotPassed(entry) }"
              :draggable="!isLocked"
              @dragstart="onDragStart(entry)"
              @dragend="draggingId = null"
              @click.stop="onItemClick(entry)"
            >
              <svg v-if="isNotPassed(entry)" class="ms-mapping-x" aria-hidden="true" preserveAspectRatio="none">
                <line x1="0" y1="0" x2="100%" y2="100%" stroke="rgba(204,0,0,0.85)" stroke-width="1.5" />
                <line x1="100%" y1="0" x2="0" y2="100%" stroke="rgba(204,0,0,0.85)" stroke-width="1.5" />
              </svg>
              <span class="ms-mapping-text">
                <span style="display: inline-flex; align-items: center; gap: 3px;">
                  <span style="font-size: 10px; color: #333">{{ entry.partnerCourseCode }}</span>
                  <CourseUrlLink v-if="entry.partnerCourseUrl" block :url="entry.partnerCourseUrl" :title="t('admin.institutions.courseUrl')" />
                </span><br />
                <span style="font-weight: 700; color: #000">{{ entry.partnerCourseName }}</span><br />
                <span style="font-size: 10px; color: #777">{{ entry.partnerCourseNameHr ?? '-' }}</span><br />
                <span style="color: #555; font-size: 10px">{{ entry.awardedEcts }} ECTS</span>
              </span>
              <button
                v-if="!isNotPassed(entry) && !isLocked"
                type="button"
                class="ms-x-btn"
                :title="t('mappingScheme.markNotPassed')"
                @click.stop="markNotPassed(entry)"
              >
                &times;
              </button>
            </div>
          </td>
        </tr>

        <template #legend>
          <div v-for="mode in modes" :key="mode" style="display: flex; align-items: center; gap: 6px">
            <span style="display: inline-block; width: 12px; height: 12px" :style="{ background: modeOutlineColor[mode] }" />
            <span style="font-size: 11px; color: var(--color-primary-light)">{{ t(`slotMode.${mode}`) }}</span>
          </div>
        </template>
      </DocTableGrid>
    </template>

    <!-- ECTS transfer dialog -->
    <EctsAmountDialog
      v-if="pendingTransfer && transferSource"
      :title="t('partnerCourses.moveMapping')"
      :course-code="transferSource.partnerCourseCode"
      :course-name="transferSource.partnerCourseName"
      :max="pendingTransfer.max"
      :model-value="transferEcts"
      @update:model-value="transferEcts = $event"
      @confirm="confirmTransfer"
      @cancel="cancelTransfer"
    />
    </template>
  </div>
</template>

<style scoped>
.ms-sem {
  border: 1px solid var(--doc-border);
  background: var(--doc-sem-bg);
  text-align: center;
  font-size: 14px;
  font-weight: bold;
  color: var(--doc-text);
  vertical-align: middle;
}
.ms-slot-cell {
  border: 1px solid var(--doc-border);
  vertical-align: top;
  padding: 8px;
}
.ms-cell-name {
  overflow-wrap: anywhere;
  hyphens: auto;
  font-size: 13px;
  font-weight: 700;
  color: #000;
  line-height: 1.3;
}
.ms-cell-code {
  font-size: 11px;
  color: #222;
  line-height: 1.3;
  margin-top: 1px;
}
.ms-mapping-item {
  position: relative;
  margin-top: 3px;
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 4px;
  background: rgba(0, 0, 0, 0.08);
  padding: 2px 4px;
  font-size: 11px;
  cursor: grab;
}
.ms-mapping-text {
  color: #000;
  line-height: 1.3;
}
.ms-mapping-notpassed {
  opacity: 0.7;
  cursor: pointer;
}
.ms-mapping-x {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
  overflow: hidden;
}
.ms-x-btn {
  flex-shrink: 0;
  color: #cc0000;
  font-size: 14px;
  line-height: 1;
  background: none;
  border: none;
  cursor: pointer;
  padding: 0;
}
</style>

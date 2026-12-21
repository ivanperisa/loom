<script setup lang="ts">
import { ref, computed, reactive, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useLearningAgreementDraftStore } from '@/stores/learningAgreementDraft.store'
import { useExchangeContext } from '@/composables/useExchangeContext'
import { useMappingSchemeQuery, useOfficialDocument, useRecognitionMutations } from '@/queries/exchange.queries'
import { useConfirm } from '@/composables/useConfirm'
import { useNotification } from '@/composables/useNotification'
import { formatDate } from '@/utils/formatDate'
import { documentStatus } from '@/utils/documentStatus'
import type { CourseGradesRequest } from '@/types/recognition.types'
import UnsavedChangesBar from '@/components/common/UnsavedChangesBar.vue'
import RecognitionTable from '@/components/exchange/RecognitionTable.vue'
import DocumentHistoryDrawer from '@/components/exchange/DocumentHistoryDrawer.vue'
import ActionButton from '@/components/common/ActionButton.vue'
import StatusBadge from '@/components/common/StatusBadge.vue'
import PanelHeaderBar from '@/components/common/PanelHeaderBar.vue'
import AuditInfo from '@/components/common/AuditInfo.vue'
import ErrorAlert from '@/components/common/ErrorAlert.vue'

import { ChevronDownIcon, ClockIcon, FileTextIcon, FileSpreadsheetIcon } from '@lucide/vue'
import ActionSheet, { type SheetAction } from '@/components/common/ActionSheet.vue'

const props = defineProps<{
  exchangeId: string
  homeProfileName: string
}>()

const { t, locale } = useI18n()
const draft = useLearningAgreementDraftStore()
const { recognition, recognitionQuery, isCoordinator } = useExchangeContext()
const mappingSchemeQuery = useMappingSchemeQuery(() => props.exchangeId)
const mutations = useRecognitionMutations(() => props.exchangeId)
const officialDocument = useOfficialDocument(() => props.exchangeId)
/** Unsaved learning agreement changes would be left out of the frozen version, so starting waits for them. */
const learningAgreementHasUnsavedChanges = computed(() => draft.exchangeId === props.exchangeId && draft.isDirty)
const { confirm } = useConfirm()
const { notifySuccess } = useNotification()

const loading = computed(() => recognitionQuery.isPending.value || mappingSchemeQuery.isPending.value)
const loadError = computed(() => recognitionQuery.error.value ?? mappingSchemeQuery.error.value)
const isSaving = computed(() => mutations.saveGrades.isPending.value)
const starting = computed(() => mutations.start.isPending.value)
const showHistory = ref(false)
const sheetOpen = ref(false)
function sheetActions(): SheetAction[] {
  const actions: SheetAction[] = [
    { label: t('documents.official'), icon: FileSpreadsheetIcon, disabled: officialDocument.isPending.value, run: downloadOfficial },
  ]
  if (isStarted.value) actions.push({ label: t('recognition.actions.history'), icon: ClockIcon, run: () => (showHistory.value = true) })
  return actions
}

interface GradeData {
  enrollmentStatus: string
  originalGrade: string
  ectsGrade: string
  hrGrade: string
  examDate: string
}

const isStarted = computed(() => recognition.value?.isStarted ?? false)
const isApproved = computed(() => recognition.value?.status === documentStatus.Approved)

function byCourseName<T extends { partnerCourseName: string | null }>(entries: T[]): T[] {
  return entries.slice().sort((a, b) => (a.partnerCourseName ?? '').localeCompare(b.partnerCourseName ?? ''))
}

// Table 1: the latest approved learning agreement version (computed by the server, never the draft).
const agreedEntries = computed(() => byCourseName(recognition.value?.agreed ?? []).map((e) => ({ ...e, enrollmentStatus: null })))

// Before the first approval: the saved learning agreement in the same layout, so the planned recognition can be checked early.
const proposedEntries = computed(() => byCourseName(recognition.value?.proposed ?? []).map((e) => ({ ...e, enrollmentStatus: null })))
const showsProposed = computed(() => agreedEntries.value.length === 0 && proposedEntries.value.length > 0)

// Table 2: one result per partner course; the mapping scheme's placements carry it.
const resultEntries = computed(() => byCourseName(mappingSchemeQuery.data.value?.entries ?? []))

const editableGrades = reactive<Record<string, GradeData>>({})

function initGrades() {
  for (const key of Object.keys(editableGrades)) delete editableGrades[key]
  for (const entry of resultEntries.value) {
    const key = entry.partnerCourseId
    if (editableGrades[key]) continue
    editableGrades[key] = {
      enrollmentStatus: entry.enrollmentStatus ?? '',
      originalGrade: entry.originalGrade ?? '',
      ectsGrade: entry.ectsGrade ?? '',
      hrGrade: entry.hrGrade ?? '',
      examDate: entry.examDate ?? '',
    }
  }
}

const changedGrades = computed<CourseGradesRequest[]>(() => {
  const seen = new Set<number>()
  const changed: CourseGradesRequest[] = []
  for (const e of resultEntries.value) {
    if (seen.has(e.partnerCourseId)) continue
    seen.add(e.partnerCourseId)
    const g = editableGrades[e.partnerCourseId]
    if (!g) continue
    const differs =
      (e.enrollmentStatus ?? '') !== g.enrollmentStatus ||
      (e.originalGrade ?? '') !== g.originalGrade ||
      (e.ectsGrade ?? '') !== g.ectsGrade ||
      (e.hrGrade ?? '') !== g.hrGrade ||
      (e.examDate ?? '') !== g.examDate
    if (differs) {
      changed.push({
        partnerCourseId: e.partnerCourseId,
        enrollmentStatus: g.enrollmentStatus || null,
        originalGrade: g.originalGrade || null,
        ectsGrade: g.ectsGrade || null,
        hrGrade: g.hrGrade || null,
        examDate: g.examDate || null,
      })
    }
  }
  return changed
})

// Saved grades replace the edits (after load, save, start, or a change to the mapping scheme).
watch(() => mappingSchemeQuery.data.value, initGrades, { immediate: true })

function saveAll() {
  mutations.saveGrades.mutate({ entries: changedGrades.value })
}

async function startFinalRecognition() {
  const ok = await confirm({
    title: t('recognition.start.confirmTitle'),
    message: t('recognition.start.confirmMessage'),
    confirmLabel: t('recognition.start.confirmButton'),
    variant: 'danger',
  })
  if (!ok) return
  try {
    await mutations.start.mutateAsync()
    notifySuccess(t('recognition.start.done'))
  } catch {
    // The toast already says why.
  }
}

function setStatus(status: typeof documentStatus.Draft | typeof documentStatus.Approved) {
  mutations.setStatus.mutate({ status })
}

function downloadOfficial() {
  officialDocument.mutate(locale.value)
}
</script>

<template>
  <div>
    <DocumentHistoryDrawer
      v-if="showHistory"
      :exchange-id="exchangeId"
      document="recognition"
      :can-restore="false"
      @close="showHistory = false"
    />

    <div v-if="loading" class="space-y-3">
      <div v-for="i in 3" :key="i" class="h-14 animate-pulse rounded bg-primary/20"></div>
    </div>

    <ErrorAlert v-else-if="loadError" :error="loadError" @retry="recognitionQuery.refetch(); mappingSchemeQuery.refetch()" />

    <template v-else-if="recognition">
      <PanelHeaderBar :home-profile-name="homeProfileName">
        <template #left>
          <StatusBadge v-if="isStarted" :status="recognition.status" />
          <div class="flex gap-1.5">
            <ActionButton v-if="isStarted" class="sm:hidden" @click="sheetOpen = true">
              <FileTextIcon aria-hidden="true" :size="13" />
              {{ t('exchange.documentMenu') }}
              <ChevronDownIcon aria-hidden="true" :size="13" />
            </ActionButton>
            <ActionSheet v-if="sheetOpen" :title="t('exchange.documentMenu')" :actions="sheetActions()" @close="sheetOpen = false" />
            <ActionButton :class="{ 'max-sm:hidden': isStarted }" :disabled="officialDocument.isPending.value" :title="t('documents.officialHint')" @click="downloadOfficial">
              <FileSpreadsheetIcon :size="12" :stroke-width="2.5" />
              <span class="sm:max-xl:sr-only">{{ t('documents.official') }}</span>
            </ActionButton>
            <ActionButton v-if="isStarted" class="max-sm:hidden" :title="t('recognition.actions.history')" @click="showHistory = true">
              <ClockIcon :size="12" :stroke-width="2.5" />
              <span class="sm:max-xl:sr-only">{{ t('recognition.actions.history') }}</span>
            </ActionButton>
          </div>
        </template>
        <template #right>
          <template v-if="isCoordinator && isStarted">
            <button
              v-if="!isApproved"
              type="button"
              class="btn btn-primary"
              :disabled="changedGrades.length > 0"
              :title="changedGrades.length > 0 ? t('recognition.actions.saveFirst') : ''"
              @click="setStatus(documentStatus.Approved)"
            >
              {{ t('recognition.actions.approve') }}
            </button>
            <button
              v-else
              type="button"
              class="btn btn-secondary"
              @click="setStatus(documentStatus.Draft)"
            >
              {{ t('recognition.actions.backToDraft') }}
            </button>
          </template>
        </template>
      </PanelHeaderBar>

      <AuditInfo
        v-if="isStarted"
        :last-modified-at="recognition.lastModifiedAt"
        :last-modified-by-name="recognition.lastModifiedByName"
        :signed-at="recognition.signedAt"
        :signed-by-name="recognition.signedByName"
      />

      <UnsavedChangesBar
        v-if="isStarted && !isApproved && changedGrades.length > 0"
        :saving="isSaving"
        @save="saveAll"
        @discard="initGrades"
      />

      <!-- Table 1: agreed recognition (frozen once final recognition starts) -->
      <h3 class="mb-2 text-sm font-semibold text-light/80">
        {{ showsProposed ? t('recognition.proposedMappingTitle') : t('recognition.agreedMappingTitle') }}
      </h3>
      <template v-if="showsProposed">
        <RecognitionTable :entries="proposedEntries" :readonly="true" />
        <p class="mt-2 text-xs text-light/50">{{ t('recognition.proposedHint') }}</p>
      </template>
      <div v-else-if="agreedEntries.length === 0" class="rounded-xl border border-primary/20 bg-dark-2 p-8 text-center">
        <p class="text-light/60">{{ t('recognition.noAgreed') }}</p>
      </div>
      <RecognitionTable v-else :entries="agreedEntries" :readonly="true" />

      <!-- Before final recognition: the step that starts it -->
      <section v-if="!isStarted && agreedEntries.length > 0" class="start-card" aria-labelledby="start-final-title">
        <h3 id="start-final-title" class="text-sm font-semibold text-light">{{ t('recognition.start.title') }}</h3>
        <p class="mt-1 text-xs text-light/70">{{ t('recognition.start.explanation') }}</p>
        <div class="mt-3 flex flex-wrap items-center gap-3">
          <button
            type="button"
            class="btn btn-primary"
            :disabled="!recognition.canStart || starting || learningAgreementHasUnsavedChanges"
            @click="startFinalRecognition"
          >
            {{ t('recognition.start.button') }}
          </button>
          <span v-if="!recognition.canStart" class="text-xs text-light/60">{{ t('recognition.start.needsApproval') }}</span>
          <span v-else-if="learningAgreementHasUnsavedChanges" class="text-xs text-light/60">{{ t('recognition.start.unsavedLearningAgreement') }}</span>
        </div>
      </section>

      <!-- After: table 2, the results with grades -->
      <template v-else-if="isStarted">
        <h3 class="mb-2 mt-8 text-sm font-semibold text-light/80">
          {{ t('recognition.finalRecognitionTitle') }}
          <span class="font-normal text-light/50">
            · {{ t('recognition.startedBy', { date: formatDate(recognition.startedAt ?? '', locale), name: recognition.startedByName ?? '—' }) }}
          </span>
        </h3>
        <RecognitionTable :entries="resultEntries" :readonly="false" :locked="isApproved" :editable-grades="editableGrades" />
        <p class="mt-2 text-xs text-light/50">
          {{ isApproved ? t('recognition.approvedHint') : t('recognition.finalRecognitionHint') }}
        </p>
      </template>
    </template>
  </div>
</template>

<style scoped>
.start-card {
  margin-top: 24px;
  padding: 16px;
  border-radius: 12px;
  border: 1px dashed color-mix(in srgb, var(--color-primary) 45%, transparent);
  background: color-mix(in srgb, var(--color-primary) 6%, transparent);
}
</style>

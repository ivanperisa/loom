<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import ActionButton from '@/components/common/ActionButton.vue'
import DocumentHistoryDrawer from '@/components/exchange/DocumentHistoryDrawer.vue'
import ImportPreviewModal from '@/components/exchange/ImportPreviewModal.vue'
import { useLearningAgreementMutations } from '@/queries/exchange.queries'
import { useNotification } from '@/composables/useNotification'
import type { MappingExportDto } from '@/types/learningAgreement.types'
import { ChevronDownIcon, ClockIcon, FileTextIcon, DownloadIcon, UploadIcon } from '@lucide/vue'
import ActionSheet, { type SheetAction } from '@/components/common/ActionSheet.vue'

/** The learning agreement's document actions: export/import (JSON) and the version history. */
const props = defineProps<{
  exchangeId: string
  /** Import and restore change the draft, so they need an editable learning agreement. */
  editable: boolean
}>()

const { t } = useI18n()
const { notifyError } = useNotification()
const learningAgreementMutations = useLearningAgreementMutations(() => props.exchangeId)

const showHistory = ref(false)
const sheetOpen = ref(false)
const sheetActions = (): SheetAction[] => [
  { label: t('learningAgreement.actions.export'), icon: DownloadIcon, disabled: learningAgreementMutations.exportFile.isPending.value, run: () => learningAgreementMutations.exportFile.mutate() },
  { label: t('learningAgreement.actions.import'), icon: UploadIcon, disabled: !props.editable, run: () => fileInput.value?.click() },
  { label: t('learningAgreement.actions.history'), icon: ClockIcon, run: () => (showHistory.value = true) },
]
const importDto = ref<MappingExportDto | null>(null)
const fileInput = ref<HTMLInputElement | null>(null)

async function readImportFile(e: Event) {
  const input = e.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  if (!file) return
  try {
    importDto.value = JSON.parse(await file.text()) as MappingExportDto
  } catch {
    notifyError(t('learningAgreement.import.invalidJson'))
  }
}
</script>

<template>
  <div class="flex gap-1.5">
    <ActionButton class="sm:hidden" @click="sheetOpen = true">
      <FileTextIcon aria-hidden="true" :size="13" />
      {{ t('exchange.documentMenu') }}
      <ChevronDownIcon aria-hidden="true" :size="13" />
    </ActionButton>
    <ActionSheet v-if="sheetOpen" :title="t('exchange.documentMenu')" :actions="sheetActions()" @close="sheetOpen = false" />
    <ActionButton class="max-sm:hidden" :disabled="learningAgreementMutations.exportFile.isPending.value" :title="t('learningAgreement.actions.exportHint')" @click="learningAgreementMutations.exportFile.mutate()">
      <DownloadIcon aria-hidden="true" :size="12" :stroke-width="2.5" />
      <span class="sm:max-xl:sr-only">{{ t('learningAgreement.actions.export') }}</span>
    </ActionButton>
    <ActionButton class="max-sm:hidden" :disabled="!editable" :title="editable ? t('learningAgreement.actions.import') : t('learningAgreement.import.lockedHint')" @click="fileInput?.click()">
      <UploadIcon aria-hidden="true" :size="12" :stroke-width="2.5" />
      <span class="sm:max-xl:sr-only">{{ t('learningAgreement.actions.import') }}</span>
    </ActionButton>
    <ActionButton class="max-sm:hidden" :title="t('learningAgreement.actions.history')" @click="showHistory = true">
      <ClockIcon aria-hidden="true" :size="12" :stroke-width="2.5" />
      <span class="sm:max-xl:sr-only">{{ t('learningAgreement.actions.history') }}</span>
    </ActionButton>

    <input ref="fileInput" type="file" accept=".json" class="hidden" :aria-label="t('learningAgreement.actions.import')" @change="readImportFile" />

    <DocumentHistoryDrawer
      v-if="showHistory"
      :exchange-id="exchangeId"
      document="learningAgreement"
      :can-restore="editable"
      @close="showHistory = false"
    />
    <ImportPreviewModal v-if="importDto" :dto="importDto" :exchange-id="exchangeId" @close="importDto = null" />
  </div>
</template>

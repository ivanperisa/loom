<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch, toRef } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useI18n } from 'vue-i18n'
import LearningAgreementPanel from '@/components/exchange/LearningAgreementPanel.vue'
import RecognitionPanel from '@/components/exchange/RecognitionPanel.vue'
import MappingSchemePanel from '@/components/exchange/MappingSchemePanel.vue'
import NotesModal from '@/components/exchange/NotesModal.vue'
import EditExchangeModal from '@/components/exchange/EditExchangeModal.vue'
import BaseModal from '@/components/common/BaseModal.vue'
import ErrorAlert from '@/components/common/ErrorAlert.vue'
import TabBar, { tabId, tabPanelId } from '@/components/common/TabBar.vue'
import { provideExchangeContext } from '@/composables/useExchangeContext'
import { useExchangeMutations, useLearningAgreementMutations, useRecognitionMutations, useRelatedExchangesQuery } from '@/queries/exchange.queries'
import type { TabStepState } from '@/components/common/TabBar.vue'
import { statusDotClass } from '@/utils/statusColors'
import { useAuthStore } from '@/stores/auth.store'
import { useConfirm } from '@/composables/useConfirm'
import { documentStatus } from '@/utils/documentStatus'
import { toApiError } from '@/utils/apiError'
import { useCopyAccessLink } from '@/composables/useCopyAccessLink'
import { BookOpenIcon, CalendarIcon, CheckIcon, ChevronDownIcon, ChevronLeftIcon, ExternalLinkIcon, GraduationCapIcon, LinkIcon, NotebookPenIcon, RefreshCwIcon, SquarePenIcon, Trash2Icon, UserRoundIcon, XIcon } from '@lucide/vue'

const props = withDefaults(
  defineProps<{
    exchangeId: string
    /** Opened through an access link, without an account. */
    guest?: boolean
  }>(),
  { guest: false },
)

const router = useRouter()
const route = useRoute()
const { t, locale } = useI18n()
const authStore = useAuthStore()
const { confirm } = useConfirm()

const { exchange, learningAgreement, recognition, exchangeQuery, isCoordinator } = provideExchangeContext(
  toRef(props, 'exchangeId'),
  toRef(props, 'guest'),
)
const exchangeMutations = useExchangeMutations(toRef(props, 'exchangeId'))
const learningAgreementMutations = useLearningAgreementMutations(toRef(props, 'exchangeId'))
const recognitionMutations = useRecognitionMutations(toRef(props, 'exchangeId'))

const VALID_TABS = ['learningAgreement', 'recognition', 'mappingScheme'] as const
type ExchangeTab = (typeof VALID_TABS)[number]
const activeTab = ref<ExchangeTab>(
  VALID_TABS.includes(route.query.tab as ExchangeTab) ? (route.query.tab as ExchangeTab) : 'learningAgreement',
)
watch(activeTab, (tab) => router.replace({ query: { ...route.query, tab } }))
const tabs = computed(() => {
  const agreementApproved = learningAgreement.value?.status === documentStatus.Approved
  const agreementEverApproved = (learningAgreement.value?.signedCount ?? 0) > 0
  const recognitionStarted = recognition.value?.isStarted ?? false
  const recognitionApproved = recognitionStarted && recognition.value?.status === documentStatus.Approved
  const stages: { key: ExchangeTab; label: string; shortLabel: string; state: TabStepState; hint?: string; started: boolean }[] = [
    {
      key: 'learningAgreement',
      label: t('exchange.tabs.learningAgreement'),
      shortLabel: t('exchange.tabsShort.learningAgreement'),
      state: agreementApproved ? 'done' : 'todo',
      started: true,
    },
    {
      key: 'recognition',
      label: t('exchange.tabs.recognition'),
      shortLabel: t('exchange.tabsShort.recognition'),
      state: recognitionApproved ? 'done' : agreementApproved || agreementEverApproved || recognitionStarted ? 'todo' : 'locked',
      hint: t('exchange.stepRecognitionLocked'),
      started: recognitionStarted,
    },
    {
      key: 'mappingScheme',
      label: t('exchange.tabs.mappingScheme'),
      shortLabel: t('exchange.tabsShort.mappingScheme'),
      state: recognitionApproved ? 'done' : recognitionStarted ? 'todo' : 'locked',
      hint: t('exchange.stepMappingLocked'),
      started: recognitionStarted,
    },
  ]
  const current = stages.find((s) => s.state === 'todo')
  return stages.map(({ started, ...stage }) =>
    stage.key === current?.key
      ? { ...stage, state: 'current' as const, hint: started ? t('exchange.stepInProgress') : t('exchange.stepNext') }
      : { ...stage, hint: stage.state === 'locked' ? stage.hint : undefined },
  )
})

const studySemesterLabel = computed(() => {
  const nums = (exchange.value?.studySemesters ?? []).slice().sort((x: number, y: number) => x - y)
  const list = locale.value === 'hr' ? nums.map((n) => `${n}.`).join(', ') : nums.join(', ')
  return t('exchange.studySemesterShort', { list }, nums.length)
})

const backLink = computed(() =>
  authStore.canActAsCoordinator && isCoordinator.value
    ? { to: '/coordinator', label: t('coordinator.title') }
    : { to: '/home', label: t('nav.home') },
)

const relatedQuery = useRelatedExchangesQuery(
  exchange,
  () => exchange.value?.studentId === authStore.user?.id,
  () => !props.guest,
)
const relatedExchanges = computed(() => relatedQuery.data.value ?? [])
const showSwitcher = ref(false)
function handleSwitcherOutsideClick(e: MouseEvent) {
  if (!(e.target as HTMLElement).closest('[data-switcher-anchor]')) showSwitcher.value = false
}
onMounted(() => document.addEventListener('click', handleSwitcherOutsideClick))
onUnmounted(() => document.removeEventListener('click', handleSwitcherOutsideClick))
function openRelated(guid: string) {
  showSwitcher.value = false
  if (guid.toLowerCase() !== props.exchangeId.toLowerCase()) router.push(`/exchange/${guid}`)
}

const accessLink = useCopyAccessLink()

async function copyAccessLink() {
  if (exchange.value) await accessLink.copyAccessLink(exchange.value.guid)
}

const regenerating = ref(false)

async function regenerateAccessLink() {
  const ex = exchange.value
  if (!ex) return
  const ok = await confirm({ title: t('exchangeAccess.regenerateConfirm') })
  if (!ok) return
  regenerating.value = true
  try {
    // The exchange keeps its id; only the link's secret changes, so the page stays where it is.
    await accessLink.regenerateAccessLink(ex.guid)
  } finally {
    regenerating.value = false
  }
}

const showEwpModal = ref(false)
const ewpLinkInput = ref('')

function openEwpModal() {
  ewpLinkInput.value = exchange.value?.ewpLink ?? ''
  showEwpModal.value = true
}

async function saveEwpLink() {
  const ex = exchange.value
  if (!ex) return
  await exchangeMutations.update.mutateAsync({
    academicYear: ex.academicYear,
    semesterType: ex.semesterType,
    studySemesters: ex.studySemesters,
    coordinatorId: ex.coordinatorId,
    mentor: ex.mentor,
    ewpLink: ewpLinkInput.value.trim() || null,
  })
  showEwpModal.value = false
}

const showActionsMenu = ref(false)
function closeActionsMenu() {
  showActionsMenu.value = false
}
function handleActionsMenuOutsideClick(e: MouseEvent) {
  if (!(e.target as HTMLElement).closest('[data-menu-anchor]')) closeActionsMenu()
}
onMounted(() => document.addEventListener('click', handleActionsMenuOutsideClick))
onUnmounted(() => document.removeEventListener('click', handleActionsMenuOutsideClick))

// Only the coordinator hands out the link; guests and others would just get refused.
const canManageAccessLink = computed(() => isCoordinator.value && !!exchange.value?.studentIsPlaceholder)

const canDelete = computed(
  () =>
    !props.guest &&
    !!exchange.value &&
    learningAgreement.value?.status === documentStatus.Draft &&
    recognition.value?.status === documentStatus.Draft,
)

const homePath = () => (authStore.canActAsCoordinator ? '/coordinator' : '/home')

async function confirmDelete() {
  const ok = await confirm({ title: t('home.deleteConfirm') })
  if (!ok) return
  await exchangeMutations.remove.mutateAsync()
  router.push(homePath())
}

const showEdit = ref(false)

const learningAgreementMappedSemesters = computed(() => {
  const agreement = learningAgreement.value
  if (!agreement) return []
  const slotSemester = new Map(agreement.slots.map((s) => [s.id, s.semester]))
  const semesters = new Set<number>()
  for (const entry of agreement.entries) {
    if (entry.isDeleted || entry.partnerCourseId === null) continue
    const sem = slotSemester.get(entry.homeSlotId)
    if (sem !== undefined) semesters.add(sem)
  }
  return Array.from(semesters)
})

const showNotes = ref(false)
const savingNotes = computed(() => learningAgreementMutations.setMessage.isPending.value || recognitionMutations.setMessage.isPending.value)

async function saveNotes(learningAgreementMessage: string | null, rec: string | null) {
  await Promise.all([learningAgreementMutations.setMessage.mutateAsync(learningAgreementMessage), recognitionMutations.setMessage.mutateAsync(rec)])
  showNotes.value = false
}

// Someone else's exchange, or one that is gone: back to the list. Guests stay and see why.
watch(exchangeQuery.error, (error) => {
  const status = toApiError(error).status
  if (error && !props.guest && (status === 403 || status === 404)) router.replace(homePath())
})
</script>

<template>
  <!-- Loading skeleton -->
  <div v-if="exchangeQuery.isPending.value" class="space-y-4">
    <div class="animate-pulse rounded-xl border border-primary/20 bg-dark-2 p-6">
      <div class="h-6 w-64 rounded bg-primary/20"></div>
      <div class="mt-3 h-4 w-96 rounded bg-primary/20"></div>
      <div class="mt-4 grid grid-cols-3 gap-4">
        <div class="h-4 rounded bg-primary/20"></div>
        <div class="h-4 rounded bg-primary/20"></div>
        <div class="h-4 rounded bg-primary/20"></div>
      </div>
    </div>
  </div>

  <!-- Exchange loaded -->
  <template v-else-if="exchange">
    <nav v-if="!guest" class="mb-3 flex items-center gap-1 text-sm" :aria-label="t('exchange.breadcrumb')">
      <button
        v-if="relatedExchanges.length > 1"
        type="button"
        data-switcher-anchor
        class="order-last ml-auto inline-flex items-center gap-1 rounded-full bg-primary-fill py-1 pl-2.5 pr-1.5 text-xs font-semibold text-primary-text sm:hidden"
        :aria-expanded="showSwitcher"
        aria-haspopup="true"
        @click.stop="showSwitcher = !showSwitcher"
      >
        {{ t('exchange.exchangeCount', { n: relatedExchanges.length }) }}
        <ChevronDownIcon class="h-3.5 w-3.5 transition" :class="{ 'rotate-180': showSwitcher }" />
      </button>
      <RouterLink :to="backLink.to" class="inline-flex items-center gap-1 text-light/60 transition hover:text-primary-text">
        <ChevronLeftIcon class="h-4 w-4" />
        {{ backLink.label }}
      </RouterLink>
      <template v-if="isCoordinator && exchange.studentName">
        <span class="text-light/30 max-sm:hidden" aria-hidden="true">/</span>
        <span class="truncate text-light/80 max-sm:hidden" aria-current="page">{{ exchange.studentName }}</span>
      </template>
    </nav>

    <!-- Exchange header -->
    <div class="sm:rounded-xl sm:border sm:border-primary/20 sm:bg-dark-2">
      <div class="flex items-start justify-between gap-x-6 gap-y-3 sm:flex-wrap sm:items-center sm:px-4 sm:py-3">
        <div class="flex min-w-0 items-center">
          <div class="min-w-0">
            <p v-if="isCoordinator && exchange.studentName" class="text-lg font-bold text-light">
              {{ exchange.studentName }}
              <span v-if="exchange.studentJmbag" class="ml-1.5 font-mono text-xs font-normal text-light/50">{{ exchange.studentJmbag }}</span>
            </p>
            <div class="relative" data-switcher-anchor>
              <button
                v-if="relatedExchanges.length > 1"
                type="button"
                class="max-w-full rounded-md text-left transition hover:text-primary-strong sm:inline-flex sm:items-center sm:gap-1.5"
                :class="isCoordinator && exchange.studentName ? 'mt-0.5 text-base font-semibold text-primary-text' : 'text-lg font-bold text-light'"
                :aria-expanded="showSwitcher"
                aria-haspopup="true"
                :title="t('exchange.switchExchange')"
                @click.stop="showSwitcher = !showSwitcher"
              >
                <span class="sm:truncate">{{ exchange.partnerInstitutionName }}</span>
                <span class="inline-flex shrink-0 items-center gap-0.5 whitespace-nowrap rounded-full bg-primary-fill py-0.5 pl-2 pr-1 text-[11px] font-semibold text-primary-text max-sm:hidden">
                  {{ t('exchange.exchangeCount', { n: relatedExchanges.length }) }}
                  <ChevronDownIcon class="h-3.5 w-3.5 transition" :class="{ 'rotate-180': showSwitcher }" />
                </span>
              </button>
              <p
                v-else
                :class="isCoordinator && exchange.studentName ? 'mt-0.5 text-base font-semibold text-primary-text' : 'text-lg font-bold text-light'"
              >
                {{ exchange.partnerInstitutionName }}
              </p>
              <div
                v-if="showSwitcher"
                class="absolute left-0 top-full z-20 mt-1 w-[min(380px,calc(100vw-2rem))] rounded-xl border border-primary/20 bg-dark-2 p-1.5 shadow-2xl shadow-black/50"
              >
                <p class="px-2.5 pb-1 pt-1 text-[10px] font-semibold uppercase tracking-wider text-light/40">
                  {{ t('exchange.studentExchanges') }}
                </p>
                <button
                  v-for="ex in relatedExchanges"
                  :key="ex.guid"
                  type="button"
                  class="menu-item items-start"
                  :aria-current="ex.guid.toLowerCase() === exchangeId.toLowerCase() ? 'page' : undefined"
                  @click="openRelated(ex.guid)"
                >
                  <span class="mt-0.5 w-3.5 shrink-0">
                    <CheckIcon v-if="ex.guid.toLowerCase() === exchangeId.toLowerCase()" class="h-3.5 w-3.5 !text-primary-text" />
                  </span>
                  <span class="min-w-0">
                    <span class="block font-medium">{{ ex.partnerInstitutionName }}</span>
                    <span class="mt-0.5 flex items-center gap-1.5 text-xs text-light/50">
                      <span class="h-1.5 w-1.5 shrink-0 rounded-full" :class="statusDotClass[ex.learningAgreementStatus]"></span>
                      {{ ex.academicYear }} · {{ t(`exchangeSemester.${ex.semesterType}`) }} · {{ t(`documentStatus.${ex.learningAgreementStatus}`) }}
                    </span>
                  </span>
                </button>
              </div>
            </div>
            <p class="mt-2 flex flex-wrap items-center gap-x-4 gap-y-1 text-[13px] text-light/60 sm:mt-1.5 sm:text-sm">
              <span class="inline-flex items-center gap-1.5">
                <CalendarIcon class="h-3.5 w-3.5 shrink-0 text-light/40" aria-hidden="true" />
                {{ t('exchange.periodLabel', { semester: t(`exchangeSemester.${exchange.semesterType}`), year: exchange.academicYear }) }}
              </span>
              <span class="inline-flex items-center gap-1.5">
                <GraduationCapIcon class="h-3.5 w-3.5 shrink-0 text-light/40" aria-hidden="true" />
                {{ studySemesterLabel }}
              </span>
              <span class="inline-flex items-start gap-1.5 sm:hidden">
                <BookOpenIcon class="mt-0.5 h-3.5 w-3.5 shrink-0 text-light/40" aria-hidden="true" />
                {{ exchange.homeProfile.name }}
              </span>
              <span class="inline-flex items-center gap-1.5">
                <UserRoundIcon class="h-3.5 w-3.5 shrink-0 text-light/40" aria-hidden="true" />
                {{ t('exchange.coordinatorLabel') }}: <span class="text-light/80">{{ exchange.coordinatorName ?? t('exchange.noCoordinator') }}</span>
              </span>
              <span v-if="exchange.mentor" class="inline-flex items-center gap-1.5">
                <UserRoundIcon class="h-3.5 w-3.5 shrink-0 text-light/40" aria-hidden="true" />
                {{ t('exchange.mentor') }}: <span class="text-light/80">{{ exchange.mentor }}</span>
              </span>
            </p>
          </div>
        </div>

        <div class="-mr-1.5 flex shrink-0 items-center gap-1 sm:mr-0 sm:gap-2">
          <a
            v-if="exchange.ewpLink"
            :href="exchange.ewpLink"
            target="_blank"
            rel="noopener noreferrer"
            class="btn-icon h-10 w-10 sm:hidden"
            :aria-label="t('exchange.ewpLink')"
          >
            <ExternalLinkIcon class="h-4 w-4" />
          </a>
          <a
            v-if="exchange.ewpLink"
            :href="exchange.ewpLink"
            target="_blank"
            rel="noopener noreferrer"
            class="btn btn-secondary max-sm:hidden"
          >
            <ExternalLinkIcon :size="12" />
            {{ t('exchange.ewpLink') }}
          </a>
          <button
            v-else
            type="button"
            class="btn btn-secondary max-sm:hidden"
            @click="openEwpModal"
          >
            + {{ t('exchange.ewpLink') }}
          </button>
          <button
            v-if="canManageAccessLink"
            type="button"
            class="btn btn-primary max-sm:h-10 max-sm:w-10 max-sm:!p-0"
            :aria-label="t('exchangeAccess.copyLink')"
            :title="t('exchangeAccess.copyLink')"
            @click="copyAccessLink"
          >
            <LinkIcon class="h-4 w-4 sm:h-3 sm:w-3" />
            <span class="hidden sm:inline">{{ t('exchangeAccess.copyLink') }}</span>
          </button>

          <button
            v-if="learningAgreement"
            type="button"
            class="btn-icon relative h-10 w-10 sm:hidden"
            :aria-label="t('exchange.notes')"
            @click="showNotes = true"
          >
            <NotebookPenIcon class="h-[18px] w-[18px]" aria-hidden="true" />
            <span v-if="learningAgreement?.message || recognition?.message" class="absolute right-2 top-2 h-2 w-2 rounded-full bg-primary"></span>
          </button>
          <div class="relative" data-menu-anchor>
            <button
              type="button"
              class="btn-icon h-10 w-10 sm:h-8 sm:w-8"
              :aria-expanded="showActionsMenu"
              aria-haspopup="true"
              :aria-label="t('coordinator.table.actions')" :title="t('coordinator.table.actions')"
              @click.stop="showActionsMenu = !showActionsMenu"
            >
              &#8942;
            </button>
            <div
              v-if="showActionsMenu"
              class="absolute right-0 top-full z-10 mt-1 w-52 space-y-0.5 rounded-xl border border-primary/20 bg-dark-2 p-1.5 shadow-2xl shadow-black/50"
            >
              <button
                v-if="!exchange.ewpLink"
                type="button"
                class="menu-item sm:hidden"
                @click="closeActionsMenu(); openEwpModal()"
              >
                <ExternalLinkIcon class="h-3.5 w-3.5" />
                + {{ t('exchange.ewpLink') }}
              </button>
              <button
                type="button"
                class="menu-item"
                @click="closeActionsMenu(); showEdit = true"
              >
                <SquarePenIcon class="h-3.5 w-3.5" />
                {{ t('common.edit') }}
              </button>
              <button
                v-if="canManageAccessLink"
                type="button"
                class="menu-item"
                :disabled="regenerating"
                @click="closeActionsMenu(); regenerateAccessLink()"
              >
                <RefreshCwIcon class="h-3.5 w-3.5" />
                {{ t('exchangeAccess.regenerate') }}
              </button>
              <div v-if="canDelete" class="menu-divider" role="separator"></div>
              <button
                v-if="canDelete"
                type="button"
                class="menu-item menu-item--danger"
                :disabled="exchangeMutations.remove.isPending.value"
                @click="closeActionsMenu(); confirmDelete()"
              >
                <Trash2Icon class="h-3.5 w-3.5" />
                {{ exchangeMutations.remove.isPending.value ? t('common.loading') : t('home.deleteExchange') }}
              </button>
            </div>
          </div>
        </div>
      </div>

    </div>

    <!-- Tabs -->
    <div class="mt-5 flex items-end justify-between gap-3 border-b border-primary/20 sm:mt-4">
      <TabBar v-model="activeTab" id-prefix="exchange" :tabs="tabs" :label="t('exchange.stepsLabel')" />
      <button
        v-if="learningAgreement"
        type="button"
        class="btn btn-secondary btn-sm relative mb-1.5 shrink-0 max-sm:hidden"
        :title="t('exchange.notes')"
        @click="showNotes = true"
      >
        <NotebookPenIcon class="h-3.5 w-3.5" aria-hidden="true" />
        <span class="hidden sm:inline">{{ t('exchange.notes') }}</span>
        <span
          v-if="learningAgreement?.message || recognition?.message"
          class="absolute -right-1 -top-1 h-2 w-2 rounded-full bg-primary"
        ></span>
      </button>
    </div>

    <!-- Tab content -->
    <div :id="tabPanelId('exchange', activeTab)" class="mt-4" role="tabpanel" :aria-labelledby="tabId('exchange', activeTab)">
      <template v-if="activeTab === 'learningAgreement'">
        <LearningAgreementPanel
          :exchange-id="exchangeId"
          :home-profile-name="exchange.homeProfile.name"
        />
      </template>

      <template v-else-if="activeTab === 'recognition'">
        <RecognitionPanel
          :exchange-id="exchangeId"
          :home-profile-name="exchange.homeProfile.name"
        />
      </template>

      <template v-else-if="activeTab === 'mappingScheme'">
        <MappingSchemePanel
          :exchange-id="exchangeId"
          :home-profile-name="exchange.homeProfile.name"
        />
      </template>
    </div>
  </template>

  <ErrorAlert v-else-if="exchangeQuery.error.value" :error="exchangeQuery.error.value" @retry="exchangeQuery.refetch()" />

  <NotesModal
    v-if="showNotes"
    :learning-agreement-message="learningAgreement?.message ?? null"
    :recognition-message="recognition?.message ?? null"
    :saving="savingNotes"
    @save="saveNotes"
    @close="showNotes = false"
  />

  <EditExchangeModal
    v-if="showEdit && exchange"
    :exchange="exchange"
    :learning-agreement-mapped-semesters="learningAgreementMappedSemesters"
    @saved="showEdit = false"
    @close="showEdit = false"
  />

  <!-- EWP link modal -->
  <BaseModal v-if="showEwpModal" max-width="max-w-md" labelled-by="ewp-link-title" @close="showEwpModal = false">
    <div class="p-6">
      <div class="mb-5 flex items-center justify-between">
        <h2 id="ewp-link-title" class="text-base font-semibold text-light">{{ t('exchange.ewpLink') }}</h2>
        <button :aria-label="t('common.close')" :title="t('common.close')" type="button" class="text-light/40 transition hover:text-light" @click="showEwpModal = false">
          <XIcon :size="16" />
        </button>
      </div>

      <input
        v-model="ewpLinkInput"
        type="url"
        class="w-full rounded-lg border border-primary/20 bg-dark-2 px-3 py-2 text-sm text-light placeholder:text-light/40 focus:border-primary focus:outline-none"
        :placeholder="t('exchange.ewpLinkPlaceholder')"
        @keyup.enter="saveEwpLink"
      />

      <div class="mt-5 flex justify-end gap-2">
        <button
          type="button"
          class="btn btn-secondary"
          @click="showEwpModal = false"
        >
          {{ t('common.cancel') }}
        </button>
        <button
          type="button"
          class="btn btn-primary"
          :disabled="exchangeMutations.update.isPending.value"
          @click="saveEwpLink"
        >
          {{ exchangeMutations.update.isPending.value ? t('common.loading') : t('common.save') }}
        </button>
      </div>
    </div>
  </BaseModal>
</template>

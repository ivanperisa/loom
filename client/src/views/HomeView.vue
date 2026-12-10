<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import CreateExchangeModal from '@/components/exchange/CreateExchangeModal.vue'
import SearchableSelect from '@/components/common/SearchableSelect.vue'
import { useAuthStore } from '@/stores/auth.store'
import { useMyExchangesQuery } from '@/queries/exchange.queries'
import ErrorAlert from '@/components/common/ErrorAlert.vue'
import { userService } from '@/services/user.service'
import { statusColorClass } from '@/utils/statusColors'
import { coordinatorRequestStatus as coordinatorRequestStatusValues } from '@/utils/coordinatorRequestStatus'
import { useQuerySync } from '@/composables/useQuerySync'
import { CircleAlertIcon, ExternalLinkIcon } from '@lucide/vue'

const router = useRouter()
const authStore = useAuthStore()
const exchangesQuery = useMyExchangesQuery()
const summaries = computed(() => exchangesQuery.data.value ?? [])
const { t } = useI18n()

const showCreateModal = ref(false)
const requestingCoordinator = ref(false)

const displayName = computed(() => authStore.name?.trim() || t('common.user'))
const coordinatorRequestStatus = computed(() => authStore.user?.coordinatorRequestStatus ?? null)

const loading = computed(() => exchangesQuery.isPending.value)

const selectedAcademicYear = ref<string | null>(null)

useQuerySync({ year: selectedAcademicYear })

const academicYears = computed(() => {
  const years = new Set(summaries.value.map((ex) => ex.academicYear))
  return Array.from(years).sort().reverse()
})

const academicYearFilterOptions = computed(() => [
  { value: null, label: t('home.allYears') },
  ...academicYears.value.map((year) => ({ value: year, label: year })),
])

const filteredSummaries = computed(() => {
  if (!selectedAcademicYear.value) return summaries.value
  return summaries.value.filter((ex) => ex.academicYear === selectedAcademicYear.value)
})

const soleExchange = computed(() =>
  filteredSummaries.value.length === 1 ? filteredSummaries.value[0] : null,
)

function openCreateModal() {
  showCreateModal.value = true
}

function onExchangeCreated(exchangeId: string) {
  showCreateModal.value = false
  router.push(`/exchange/${exchangeId}`)
}

async function reRequestCoordinatorRole() {
  requestingCoordinator.value = true
  try {
    const res = await userService.requestCoordinatorRole()
    authStore.user = res.data
  } finally {
    requestingCoordinator.value = false
  }
}
</script>

<template>
  <main class="min-h-screen bg-dark">
    <section class="page-container">
      <h1 class="text-2xl font-bold text-light sm:text-3xl">
        {{ t('home.welcome', { name: displayName }) }}
      </h1>

      <!-- Pending coordinator request banner -->
      <div
        v-if="coordinatorRequestStatus === 'Pending'"
        class="mt-6 rounded-lg border border-primary/40 bg-primary/10 px-4 py-3 text-sm text-primary-text"
      >
        {{ t('home.coordinatorRequestPending') }}
      </div>

      <!-- Rejected coordinator request banner -->
      <div
        v-if="coordinatorRequestStatus === coordinatorRequestStatusValues.Rejected"
        class="mt-6 flex items-center justify-between rounded-lg border border-danger-text/35 bg-danger-fill px-4 py-3"
      >
        <span class="text-sm text-danger-text">{{ t('home.coordinatorRequestRejected') }}</span>
        <button
          type="button"
          class="btn btn-secondary btn-sm ml-4"
          :disabled="requestingCoordinator"
          @click="reRequestCoordinatorRole"
        >
          {{ requestingCoordinator ? t('common.loading') : t('home.reRequestCoordinator') }}
        </button>
      </div>

      <!-- Loading skeleton -->
      <div
        v-if="loading"
        class="mt-8 rounded-xl border border-primary/20 bg-dark-2 p-6"
      >
        <div class="animate-pulse space-y-4">
          <div class="h-5 w-48 rounded bg-primary/20"></div>
          <div class="h-4 w-64 rounded bg-primary/20"></div>
          <div class="h-4 w-40 rounded bg-primary/20"></div>
          <div class="h-10 w-36 rounded bg-primary/20"></div>
        </div>
      </div>

      <ErrorAlert v-else-if="exchangesQuery.error.value" class="mt-8" :error="exchangesQuery.error.value" @retry="exchangesQuery.refetch()" />

      <template v-else>
        <!-- Header with title + create button -->
        <div class="mt-6 flex flex-wrap items-center justify-between gap-3 sm:mt-8">
          <h2 class="text-xl font-semibold text-light">{{ t('home.myExchanges') }}</h2>
          <div class="flex w-full items-center gap-3 sm:w-auto">
            <div v-if="academicYears.length >= 1" class="min-w-0 flex-1 sm:w-40 sm:flex-none">
              <SearchableSelect
                v-model="selectedAcademicYear"
                :searchable="false"
                :options="academicYearFilterOptions"
              />
            </div>
            <button
              type="button"
              class="btn btn-primary ml-auto shrink-0 sm:ml-0 sm:px-6 sm:py-2.5"
              @click="openCreateModal"
            >
              + {{ t('home.createNew') }}
            </button>
          </div>
        </div>

        <!-- No exchanges -->
        <div
          v-if="filteredSummaries.length === 0"
          class="mt-4 rounded-xl border border-primary/20 bg-dark-2 p-6 text-center"
        >
          <CircleAlertIcon class="mx-auto h-12 w-12 text-light/60" />
          <p class="mt-3 text-light/60">{{ t('home.noExchange') }}</p>
        </div>

        <!-- Single exchange: a summary card reads better than a table with one row -->
        <div v-else-if="soleExchange" class="group relative mt-4">
          <RouterLink
            :to="`/exchange/${soleExchange.guid}`"
            class="absolute inset-0 z-0 rounded-xl focus-visible:outline focus-visible:outline-2 focus-visible:outline-primary focus-visible:-outline-offset-2"
            :aria-label="`${soleExchange.partnerInstitutionName} — ${soleExchange.academicYear}`"
          />
          <div class="relative pointer-events-none rounded-xl border border-primary/20 bg-dark-2 p-5 transition group-hover:border-primary/50 group-hover:bg-dark-2/80">
            <div class="flex items-start justify-between gap-4">
              <div class="min-w-0">
                <p class="text-lg font-semibold text-light">{{ soleExchange.partnerInstitutionName }}</p>
                <p class="mt-1 text-sm text-light/50">
                  {{ soleExchange.homeProgramName
                  }}<span v-if="soleExchange.homeProfileName"> &middot; {{ soleExchange.homeProfileName }}</span>
                </p>
              </div>
              <span
                class="shrink-0 rounded-full border px-2.5 py-0.5 text-xs font-semibold"
                :class="statusColorClass[soleExchange.learningAgreementStatus]"
              >
                {{ t(`documentStatus.${soleExchange.learningAgreementStatus}`) }}
              </span>
            </div>

            <div class="mt-4 flex flex-wrap items-center gap-3 text-sm text-light/60">
              <span>{{ soleExchange.academicYear }} &middot; {{ t(`exchangeSemester.${soleExchange.semesterType}`) }}</span>
              <a
                v-if="soleExchange.ewpLink"
                :href="soleExchange.ewpLink"
                target="_blank"
                rel="noopener noreferrer"
                class="btn btn-secondary btn-sm pointer-events-auto"
                @click.stop
              >
                <ExternalLinkIcon :size="11" />
                {{ t('exchange.ewpLink') }}
              </a>
            </div>
          </div>
        </div>

        <!-- Multiple exchanges: table -->
        <div v-else class="mt-4 sm:overflow-clip sm:rounded-xl sm:border sm:border-primary/20 sm:bg-dark-2">
          <div>
            <div class="home-row-grid home-row-grid--head gap-4 border-b border-primary/20 px-4 py-2.5 text-[11px] font-semibold uppercase tracking-wider text-light/40">
              <span>{{ t('coordinator.table.exchange') }}</span>
              <span>{{ t('coordinator.table.period') }}</span>
              <span class="text-center">{{ t('coordinator.table.learningAgreement') }}</span>
              <span></span>
            </div>

            <div class="space-y-2 sm:space-y-0 sm:divide-y sm:divide-primary/10">
              <div v-for="ex in filteredSummaries" :key="ex.id" class="group relative max-sm:rounded-2xl max-sm:border max-sm:border-primary/20 max-sm:bg-dark-2">
                <RouterLink
                  :to="`/exchange/${ex.guid}`"
                  class="absolute inset-0 z-0 max-sm:rounded-2xl focus-visible:outline focus-visible:outline-2 focus-visible:outline-primary focus-visible:-outline-offset-2"
                  :aria-label="`${ex.partnerInstitutionName} — ${ex.academicYear}`"
                />
                <div class="relative pointer-events-none rounded-2xl p-4 transition group-active:bg-dark sm:hidden">
                  <div class="flex items-start justify-between gap-3">
                    <p class="min-w-0 font-semibold text-light">{{ ex.partnerInstitutionName }}</p>
                    <span class="shrink-0 rounded-full border px-2.5 py-0.5 text-xs font-semibold" :class="statusColorClass[ex.learningAgreementStatus]">
                      {{ t(`documentStatus.${ex.learningAgreementStatus}`) }}
                    </span>
                  </div>
                  <p class="mt-0.5 truncate text-xs text-light/45">
                    {{ ex.homeProgramName }}<span v-if="ex.homeProfileName"> &middot; {{ ex.homeProfileName }}</span>
                  </p>
                  <div class="mt-2 flex items-center justify-between gap-3 text-sm text-light/70">
                    <span>{{ ex.academicYear }} <span class="text-light/45">{{ t(`exchangeSemester.${ex.semesterType}`) }}</span></span>
                    <a
                      v-if="ex.ewpLink"
                      :href="ex.ewpLink"
                      target="_blank"
                      rel="noopener noreferrer"
                      :title="t('exchange.ewpLink')"
                      :aria-label="t('exchange.ewpLink')"
                      class="btn-icon pointer-events-auto h-9 w-9 shrink-0"
                      @click.stop
                    >
                      <ExternalLinkIcon :size="14" />
                    </a>
                  </div>
                </div>

                <div class="home-row-grid relative pointer-events-none gap-4 px-4 py-3 transition group-hover:bg-dark">
                  <div class="min-w-0">
                    <p class="truncate text-sm font-semibold text-light">{{ ex.partnerInstitutionName }}</p>
                    <p class="mt-0.5 truncate text-xs text-light/40">
                      {{ ex.homeProgramName
                      }}<span v-if="ex.homeProfileName"> &middot; {{ ex.homeProfileName }}</span>
                    </p>
                  </div>

                  <div class="min-w-0">
                    <p class="truncate text-sm text-light/70">{{ ex.academicYear }}</p>
                    <p class="truncate text-xs text-light/40">{{ t(`exchangeSemester.${ex.semesterType}`) }}</p>
                  </div>

                  <div class="flex justify-center">
                    <span
                      class="rounded-full border px-2.5 py-0.5 text-xs font-semibold"
                      :class="statusColorClass[ex.learningAgreementStatus]"
                    >
                      {{ t(`documentStatus.${ex.learningAgreementStatus}`) }}
                    </span>
                  </div>

                  <div class="flex items-center justify-self-center">
                    <a
                      v-if="ex.ewpLink"
                      :href="ex.ewpLink"
                      target="_blank"
                      rel="noopener noreferrer"
                      :title="t('exchange.ewpLink')"
                      class="btn-icon pointer-events-auto shrink-0"
                      @click.stop
                    >
                      <ExternalLinkIcon :size="12" />
                    </a>
                    <span v-else class="h-7 w-7 shrink-0"></span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </template>
    </section>

    <CreateExchangeModal
      v-if="showCreateModal"
      @close="showCreateModal = false"
      @created="onExchangeCreated"
    />
  </main>
</template>

<style scoped>
.home-row-grid {
  display: none;
}
@media (min-width: 640px) {
  .home-row-grid {
    display: grid;
    grid-template-columns: minmax(0, 1.6fr) 130px 130px 44px;
    align-items: center;
  }
}
</style>

<script setup lang="ts">
import { ref, computed, nextTick, watch } from 'vue'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { fetchAllPages, institutionService } from '@/services/institution.service'
import type { PartnerInstitutionAdminResponse } from '@/types/institution.types'
import SearchInput from '@/components/common/SearchInput.vue'
import SearchableSelect from '@/components/common/SearchableSelect.vue'
import ShowDeletedToggle from '@/components/common/ShowDeletedToggle.vue'
import Pagination from '@/components/common/Pagination.vue'
import SortableHeader from '@/components/common/SortableHeader.vue'
import { useConfirm } from '@/composables/useConfirm'
import { useNotification } from '@/composables/useNotification'
import { useListQuery } from '@/composables/useListQuery'
import { queryKeys } from '@/queries/keys'
import ErrorAlert from '@/components/common/ErrorAlert.vue'
import { ISO_COUNTRIES } from '@/constants/countries'
import PartnerInstitutionFormPanel from '@/components/admin/PartnerInstitutionFormPanel.vue'
import PartnerCourseList from '@/components/admin/PartnerCourseList.vue'
import FilterDisclosure from '@/components/common/FilterDisclosure.vue'
import { ChevronLeftIcon, EllipsisVerticalIcon, PlusIcon, RotateCcwIcon, SquarePenIcon, Trash2Icon, XIcon } from '@lucide/vue'
import ActionSheet, { type SheetAction } from '@/components/common/ActionSheet.vue'

const { t } = useI18n()
const { confirm } = useConfirm()
const { notifySuccess } = useNotification()

const queryClient = useQueryClient()
/** An action that failed (the list itself shows its own load error). */
const error = ref<string | null>(null)

const countryFilter = ref<string | null>(null)
const showDeleted = ref(false)

const list = useListQuery<PartnerInstitutionAdminResponse, { country: string | null; includeDeleted: boolean }>({
  key: queryKeys.partnerInstitutions,
  fetch: (params, signal) => institutionService.getPartnerInstitutions(params.includeDeleted ?? false, params, signal),
  filters: { country: countryFilter, includeDeleted: showDeleted },
  pageSize: 10,
  defaultSort: 'erasmusCode',
  syncToUrl: 'institutions',
})
const institutions = list.items
const institutionSearch = list.search

/** Institutions and every partner-institution picker (create exchange) show the change. */
const refresh = () => queryClient.invalidateQueries({ queryKey: queryKeys.partnerInstitutions })

const countryOptions = computed(() => [
  { value: null, label: t('admin.institutions.allCountries') },
  ...ISO_COUNTRIES.map(c => ({ value: c, label: t(`countries.${c}`) })),
])

const showAddInstitution = ref(false)
const addingInstitution = ref(false)
const editingInstitutionId = ref<number | null>(null)
const deletingInstitution = ref<number | null>(null)

const editingInstitution = computed(() =>
  editingInstitutionId.value ? institutions.value.find(i => i.id === editingInstitutionId.value) : undefined,
)

const route = useRoute()
const router = useRouter()
const openInstitutionId = computed(() => {
  const id = Number(route.query.institution)
  return Number.isInteger(id) && id > 0 ? id : null
})
const openInstitutionQuery = useQuery({
  queryKey: computed(() => [...queryKeys.partnerInstitutions, 'one', openInstitutionId.value]),
  queryFn: async ({ signal }) => {
    const all = await fetchAllPages((page, pageSize) => institutionService.getPartnerInstitutions(true, { page, pageSize }, signal))
    const found = all.find((i) => i.id === openInstitutionId.value)
    if (!found) throw new Error(t('admin.institutions.notFound'))
    return found
  },
  enabled: computed(() => openInstitutionId.value !== null),
  initialData: () => institutions.value.find((i) => i.id === openInstitutionId.value),
})
const openInstitution = computed(() => (openInstitutionId.value !== null ? (openInstitutionQuery.data.value ?? null) : null))
const autoOpenCreateCourse = ref(false)

watch(openInstitutionId, (id) => {
  if (id === null) autoOpenCreateCourse.value = false
  nextTick(() => window.scrollTo({ top: 0 }))
})

function drillInto(inst: PartnerInstitutionAdminResponse, autoOpenCreate = false) {
  autoOpenCreateCourse.value = autoOpenCreate
  router.push({ query: { ...route.query, institution: String(inst.id) } })
}

function backToInstitutions() {
  // Came here from the list: step back, so Forward still works. Opened from a link: go to the list.
  const back = (window.history.state as { back?: string } | null)?.back
  if (back && back.startsWith('/admin') && !back.includes('institution=')) {
    router.back()
    return
  }
  const query = { ...route.query }
  delete query.institution
  router.push({ query })
}

function toggleAddPanel() {
  editingInstitutionId.value = null
  showAddInstitution.value = !showAddInstitution.value
}

function openEditInstitution(inst: PartnerInstitutionAdminResponse) {
  editingInstitutionId.value = inst.id
  showAddInstitution.value = true
}

function closeInstitutionForm() {
  showAddInstitution.value = false
  editingInstitutionId.value = null
}

async function submitInstitutionForm(payload: { name: string; nameHr: string; country: string; city?: string; erasmusCode?: string }) {
  addingInstitution.value = true
  error.value = null
  try {
    if (editingInstitutionId.value) {
      await institutionService.updatePartnerInstitution(editingInstitutionId.value, payload)
    } else {
      await institutionService.createPartnerInstitution(payload)
      notifySuccess(t('common.created.institution'))
    }
    await refresh()
    closeInstitutionForm()
  } catch {
    error.value = t('admin.institutions.saveError')
  } finally {
    addingInstitution.value = false
  }
}

const sheetInstitution = ref<PartnerInstitutionAdminResponse | null>(null)

function institutionActions(inst: PartnerInstitutionAdminResponse): SheetAction[] {
  if (inst.isDeleted) return [{ label: t('admin.institutions.restore'), icon: RotateCcwIcon, run: () => restoreInstitution(inst.id) }]
  return [
    { label: t('admin.institutions.addCourse'), icon: PlusIcon, run: () => drillInto(inst, true) },
    {
      label: t('admin.institutions.editInstitution'),
      icon: SquarePenIcon,
      run: () => {
        openEditInstitution(inst)
        nextTick(() => window.scrollTo({ top: 0, behavior: 'smooth' }))
      },
    },
    { label: t('admin.institutions.deleteInstitution'), icon: Trash2Icon, danger: true, run: () => deleteInstitution(inst.id) },
  ]
}

async function deleteInstitution(id: number) {
  if (!await confirm({ title: t('admin.institutions.deleteConfirm') })) return
  deletingInstitution.value = id
  error.value = null
  try {
    await institutionService.deletePartnerInstitution(id)
    await refresh()
  } catch (e: unknown) {
    const err = e as { response?: { status?: number } }
    error.value = err.response?.status === 409 ? t('admin.institutions.hasExchanges') : t('admin.institutions.saveError')
  } finally {
    deletingInstitution.value = null
  }
}

async function restoreInstitution(id: number) {
  deletingInstitution.value = id
  error.value = null
  try {
    await institutionService.restorePartnerInstitution(id)
    await refresh()
  } catch {
    error.value = t('admin.institutions.saveError')
  } finally {
    deletingInstitution.value = null
  }
}

function onCourseCountChanged() {
  refresh()
}
</script>

<template>
  <div v-if="openInstitutionId !== null" class="space-y-4">
    <button type="button" class="flex items-center gap-1.5 text-sm text-light/60 transition hover:text-light" @click="backToInstitutions">
      <ChevronLeftIcon class="h-4 w-4" />
      {{ t('admin.institutions.backToInstitutions') }}
    </button>
    <ErrorAlert v-if="openInstitutionQuery.error.value" :error="openInstitutionQuery.error.value" @retry="openInstitutionQuery.refetch()" />
    <div v-else-if="!openInstitution" class="h-40 animate-pulse rounded-xl bg-dark-2"></div>
    <PartnerCourseList
      v-else
      :key="openInstitution.id"
      :institution-id="openInstitution.id"
      :institution-name="openInstitution.name"
      :institution-name-hr="openInstitution.nameHr"
      :auto-open-create="autoOpenCreateCourse"
      @count-changed="onCourseCountChanged"
    />
  </div>

  <div v-else class="space-y-4 sm:space-y-6">
    <div class="hidden items-center justify-between gap-3 sm:flex">
      <h2 class="text-xl font-semibold text-light">{{ t('admin.institutions.title') }}</h2>
      <button
        type="button"
        class="btn btn-primary sm:px-6 sm:py-2.5"
        @click="toggleAddPanel"
      >
        <PlusIcon class="h-4 w-4" />
        {{ t('admin.institutions.addButton') }}
      </button>
    </div>

    <p v-if="error" class="rounded-xl border border-danger-text/35 bg-danger-fill px-4 py-3 text-sm text-danger-text">
      {{ error }}
    </p>

    <PartnerInstitutionFormPanel
      v-if="showAddInstitution"
      :key="editingInstitutionId ?? ''"
      :institution="editingInstitution"
      :saving="addingInstitution"
      @submit="submitInstitutionForm"
      @cancel="closeInstitutionForm"
    />

    <div class="flex flex-wrap items-center gap-2 sm:gap-3">
      <SearchInput
        v-model="institutionSearch"
        :placeholder="t('admin.institutions.searchInstitutions')"
        class="min-w-0 flex-1 sm:min-w-[200px]"
      />
      <button
        type="button"
        class="btn btn-primary h-[42px] w-[42px] shrink-0 !p-0 sm:hidden"
        :aria-label="t('admin.institutions.addButton')"
        :aria-expanded="showAddInstitution"
        @click="toggleAddPanel"
      >
        <PlusIcon class="h-5 w-5" />
      </button>
      <FilterDisclosure :active-count="countryFilter ? 1 : 0">
      <SearchableSelect
        v-model="countryFilter"
        :options="countryOptions"
        :placeholder="t('admin.institutions.allCountries')"
        :search-placeholder="t('admin.institutions.countryPlaceholder')"
        :no-results-label="t('admin.institutions.noResults')"
        class="w-full sm:w-auto sm:min-w-[180px] sm:max-w-[260px]"
      />
      <ShowDeletedToggle v-if="list.hasDeleted.value" v-model="showDeleted" />
      </FilterDisclosure>
    </div>

    <div v-if="list.isPending.value" class="space-y-3">
      <div v-for="i in 4" :key="i" class="h-16 animate-pulse rounded-xl bg-dark-2"></div>
    </div>

    <ErrorAlert v-else-if="list.error.value" :error="list.error.value" @retry="list.refetch()" />

    <div v-else-if="institutions.length === 0" class="rounded-xl border border-primary/20 bg-dark-2 p-6 text-center text-light/60">
      {{ institutionSearch ? t('admin.institutions.noResults') : t('admin.institutions.empty') }}
    </div>

    <template v-else>
      <div class="lg:overflow-clip lg:rounded-xl lg:border lg:border-primary/20 lg:bg-dark-2">
        <div>
          <div class="admin-institution-grid admin-institution-grid--head hidden gap-4 border-b border-primary/20 px-4 py-2.5 text-[11px] font-semibold uppercase tracking-wider text-light/40">
            <SortableHeader :label="t('admin.institutions.columns.erasmusCode')" sort-key="erasmusCode" :active-key="list.sortKey.value" :dir="list.sortDir.value" @sort="list.toggleSort" />
            <SortableHeader :label="t('admin.institutions.columns.institution')" sort-key="name" :active-key="list.sortKey.value" :dir="list.sortDir.value" @sort="list.toggleSort" />
            <SortableHeader :label="t('admin.institutions.columns.country')" sort-key="country" :active-key="list.sortKey.value" :dir="list.sortDir.value" @sort="list.toggleSort" />
            <span>{{ t('admin.institutions.columns.city') }}</span>
            <span></span>
          </div>

          <div class="space-y-2 lg:space-y-0 lg:divide-y lg:divide-hairline-soft">
            <template v-for="inst in institutions" :key="inst.id">
            <div
              class="flex cursor-pointer items-center gap-2 rounded-2xl border border-hairline bg-dark-2 py-3.5 pl-4 pr-2 transition active:bg-dark lg:hidden"
              :class="inst.isDeleted ? 'opacity-60' : ''"
              @click="inst.isDeleted ? undefined : drillInto(inst)"
            >
              <div class="min-w-0 flex-1">
                <p class="line-clamp-2 font-semibold leading-snug text-light">{{ inst.name }}</p>
                <p class="mt-0.5 truncate text-[13px] text-light/50">
                  {{ t(`countries.${inst.country}`) }}{{ inst.city ? `, ${inst.city}` : '' }}
                </p>
                <p class="mt-2 flex flex-wrap items-center gap-2 text-xs text-light/50">
                  <span v-if="inst.erasmusCode" class="rounded border border-primary/30 bg-primary/10 px-1.5 py-0.5 font-mono text-primary-text">{{ inst.erasmusCode }}</span>
                  <span>{{ t('admin.institutions.courseCountShort', inst.courseCount) }}</span>
                </p>
              </div>
              <button
                type="button"
                class="btn-icon h-10 w-10 shrink-0"
                :aria-label="t('common.moreActions')"
                @click.stop="sheetInstitution = inst"
              >
                <EllipsisVerticalIcon class="h-5 w-5" />
              </button>
            </div>
            <div
              class="admin-institution-grid cursor-pointer gap-4 px-4 py-3 text-sm transition hover:bg-dark"
              :class="inst.isDeleted ? 'opacity-60' : ''"
              @click="drillInto(inst)"
            >
              <span class="ai-code">
                <span v-if="inst.erasmusCode" class="rounded border border-primary/30 bg-primary/10 px-1.5 py-0.5 font-mono text-xs text-primary-text">{{ inst.erasmusCode }}</span>
                <span v-else class="text-light/40">—</span>
              </span>

              <div class="ai-name min-w-0">
                <p class="truncate text-light/70" :title="inst.name">{{ inst.name }}</p>
                <p v-if="inst.nameHr && inst.nameHr !== inst.name" class="truncate text-xs text-light/40">{{ inst.nameHr }}</p>
              </div>

              <span class="ai-place truncate text-light/70">
                {{ t(`countries.${inst.country}`) }}<span class="lg:hidden">{{ inst.city ? `, ${inst.city}` : '' }}</span>
              </span>
              <span class="ai-city hidden truncate text-light/70 lg:block">{{ inst.city || '—' }}</span>

              <div class="ai-actions flex items-center justify-end gap-1" @click.stop>
                <template v-if="!inst.isDeleted">
                  <button
                    type="button"
                    class="btn-icon"
                    :title="t('admin.institutions.addCourse')"
                    @click="drillInto(inst, true)"
                  >
                    <PlusIcon class="h-3.5 w-3.5" />
                  </button>
                  <button
                    type="button"
                    class="btn-icon"
                    :title="t('admin.institutions.editInstitution')"
                    @click="openEditInstitution(inst)"
                  >
                    <SquarePenIcon class="h-3.5 w-3.5" />
                  </button>
                  <button
                    type="button"
                    class="btn-icon btn-icon-danger"
                    :disabled="deletingInstitution === inst.id"
                    :title="t('admin.institutions.deleteInstitution')"
                    @click="deleteInstitution(inst.id)"
                  >
                    <XIcon class="h-3.5 w-3.5" />
                  </button>
                </template>
                <button
                  v-else
                  type="button"
                  class="btn btn-success btn-sm"
                  :disabled="deletingInstitution === inst.id"
                  @click="restoreInstitution(inst.id)"
                >
                  {{ t('admin.institutions.restore') }}
                </button>
              </div>
            </div>
            </template>
          </div>
        </div>
      </div>

      <Pagination
        :page="list.page.value"
        :total-pages="list.totalPages.value"
        :total="list.totalCount.value"
        :per-page="list.pageSize"
        @update:page="list.page.value = $event"
      />
    </template>
  </div>

  <ActionSheet
    v-if="sheetInstitution"
    :title="sheetInstitution.name"
    :subtitle="sheetInstitution.erasmusCode ?? undefined"
    :actions="institutionActions(sheetInstitution)"
    @close="sheetInstitution = null"
  />
</template>

<style scoped>
.admin-institution-grid {
  display: none;
  align-items: center;
}
.ai-code { grid-area: code; }
.ai-name { grid-area: name; }
.ai-place { grid-area: place; }
.ai-actions { grid-area: actions; }
.ai-city { display: none; }
.admin-institution-grid--head { display: none; }
@media (min-width: 1024px) {
  .admin-institution-grid {
    display: grid;
    grid-template-columns: 110px minmax(180px, 1.6fr) minmax(110px, 0.9fr) minmax(100px, 0.9fr) 108px;
    grid-template-areas: "code name place city actions";
    row-gap: 0;
  }
  .admin-institution-grid--head { display: grid; grid-template-areas: none; }
  .ai-city { display: block; grid-area: city; }
}
</style>

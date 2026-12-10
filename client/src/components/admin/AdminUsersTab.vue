<script setup lang="ts">
import { ref, computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { adminService, type UserListResponse } from '@/services/admin.service'
import { useAuthStore } from '@/stores/auth.store'
import { userRole } from '@/utils/userRole'
import { ROLE_CHIP_CLASS } from '@/utils/roleColors'
import SearchInput from '@/components/common/SearchInput.vue'
import SearchableSelect from '@/components/common/SearchableSelect.vue'
import Pagination from '@/components/common/Pagination.vue'
import SortableHeader from '@/components/common/SortableHeader.vue'
import UserAvatar from '@/components/common/UserAvatar.vue'
import ErrorAlert from '@/components/common/ErrorAlert.vue'
import { useListQuery } from '@/composables/useListQuery'
import { useCoordinatorsQuery, useHomeInstitutionsQuery } from '@/queries/catalog.queries'
import { queryKeys } from '@/queries/keys'
import AdminEditUserModal from '@/components/admin/AdminEditUserModal.vue'
import AdminChangeRoleModal from '@/components/admin/AdminChangeRoleModal.vue'
import { useQuery } from '@tanstack/vue-query'
import { UserPlusIcon } from '@lucide/vue'
import CoordinatorRequestsSection from '@/components/admin/CoordinatorRequestsSection.vue'
import CoordinatorWhitelistSection from '@/components/admin/CoordinatorWhitelistSection.vue'
import { useRefreshAfterUserChange } from '@/queries/admin.queries'
import { EllipsisVerticalIcon, ShieldUserIcon, SquarePenIcon } from '@lucide/vue'
import ActionSheet, { type SheetAction } from '@/components/common/ActionSheet.vue'
import FilterDisclosure from '@/components/common/FilterDisclosure.vue'

const { t } = useI18n()
const auth = useAuthStore()
const refreshAfterUserChange = useRefreshAfterUserChange()

const editingUser = ref<UserListResponse | null>(null)
const roleChangeUser = ref<UserListResponse | null>(null)

// Users

const roleFilter = ref<string | null>(null)
const institutionFilter = ref<number | null>(null)
const registered = ref<boolean | null>(null)
const statusFilter = computed({
  get: () => (registered.value === null ? null : registered.value ? 'registered' : 'unregistered'),
  set: (value: string | null) => (registered.value = value === null ? null : value === 'registered'),
})

const userList = useListQuery<
  UserListResponse,
  { role: string | null; institutionId: number | null; registered: boolean | null }
>({
  key: queryKeys.adminUsers,
  fetch: (params, signal) => adminService.getAllUsers(params, signal),
  filters: { role: roleFilter, institutionId: institutionFilter, registered },
  pageSize: 10,
  defaultSort: 'name',
  syncToUrl: 'users',
})
const users = userList.items

const pendingRequestsQuery = useQuery({
  queryKey: [...queryKeys.coordinatorRequests, 'count'],
  queryFn: async ({ signal }) => (await adminService.getCoordinatorRequests({ page: 1, pageSize: 1 }, signal)).data.totalCount,
})
const pendingRequests = computed(() => pendingRequestsQuery.data.value ?? 0)
const search = userList.search

const institutionsQuery = useHomeInstitutionsQuery()
const coordinatorsQuery = useCoordinatorsQuery()

const roleOptions = computed(() => [
  { value: null, label: t('admin.users.allRoles') },
  ...[userRole.Student, userRole.Coordinator, userRole.Admin].map((r) => ({
    value: r as string,
    label: t(`admin.users.role.${r}`),
  })),
])

const institutionOptions = computed(() => [
  { value: null, label: t('admin.users.allInstitutions') },
  ...(institutionsQuery.data.value ?? []).map((i) => ({ value: i.id, label: i.name, sublabel: i.city ?? undefined })),
])

const statusOptions = computed(() => [
  { value: null, label: t('admin.users.allStatuses') },
  { value: 'registered', label: t('admin.users.status.registered') },
  { value: 'unregistered', label: t('admin.users.status.unregistered') },
])

const activeFilterCount = computed(() => [institutionFilter.value, roleFilter.value, statusFilter.value].filter((v) => v !== null).length)

const sheetUser = ref<UserListResponse | null>(null)

function userActions(u: UserListResponse): SheetAction[] {
  const actions: SheetAction[] = []
  const self = u.id === auth.user?.id
  if (!self) actions.push({ label: t('admin.users.changeRole'), icon: ShieldUserIcon, run: () => openRoleDialog(u) })
  actions.push({ label: t('admin.users.editUser'), icon: SquarePenIcon, run: () => openEditDialog(u) })
  return actions
}

function openEditDialog(user: UserListResponse) {
  editingUser.value = user
}

function openRoleDialog(user: UserListResponse) {
  roleChangeUser.value = user
}

function onUserSaved() {
  editingUser.value = null
  refreshAfterUserChange()
}

function onRoleSaved() {
  roleChangeUser.value = null
  refreshAfterUserChange()
}
</script>

<template>
  <div class="space-y-6">

    <a
      v-if="pendingRequests"
      href="#coordinator-requests"
      class="flex items-center gap-3 rounded-2xl border border-warning-text/30 bg-warning-fill px-4 py-3 text-sm text-warning-text transition hover:border-warning-text/60"
    >
      <UserPlusIcon class="h-5 w-5 shrink-0" />
      <span class="flex-1 font-medium">{{ t('admin.requests.pendingNotice', { n: pendingRequests }) }}</span>
      <span class="shrink-0 font-semibold underline-offset-2 hover:underline">{{ t('admin.requests.review') }}</span>
    </a>

    <!-- User management -->
    <section class="sm:rounded-2xl sm:border sm:border-primary/20 sm:bg-dark-2 sm:p-6">
      <div class="mb-3 flex items-baseline gap-2 sm:mb-5">
        <h2 class="text-base font-semibold text-light">{{ t('admin.users.title') }}</h2>
        <span class="text-xs text-light/30">({{ userList.totalCount.value }})</span>
      </div>

      <div class="mb-4 flex flex-wrap gap-2 sm:gap-3">
        <SearchInput v-model="search" :placeholder="t('admin.users.searchPlaceholder')" class="min-w-0 flex-1 sm:min-w-[200px]" />
        <FilterDisclosure :active-count="activeFilterCount">
          <SearchableSelect
            v-model="institutionFilter"
            :options="institutionOptions"
            :placeholder="t('admin.users.allInstitutions')"
            :search-placeholder="t('admin.users.searchInstitution')"
            :no-results-label="t('admin.users.noInstitutionResults')"
            class="w-full sm:w-auto sm:min-w-[180px] sm:max-w-[280px]"
          />
          <SearchableSelect
            v-model="roleFilter"
            :options="roleOptions"
            :placeholder="t('admin.users.allRoles')"
            :searchable="false"
            class="w-full sm:w-auto sm:min-w-[150px] sm:max-w-[220px]"
          />
          <SearchableSelect
            v-model="statusFilter"
            :options="statusOptions"
            :placeholder="t('admin.users.allStatuses')"
            :searchable="false"
            class="w-full sm:w-auto sm:min-w-[150px] sm:max-w-[220px]"
          />
        </FilterDisclosure>
      </div>

      <div v-if="userList.isPending.value" class="space-y-2">
        <div v-for="i in 5" :key="i" class="h-14 animate-pulse rounded-xl bg-dark"></div>
      </div>

      <ErrorAlert v-else-if="userList.error.value" :error="userList.error.value" @retry="userList.refetch()" />

      <template v-else>
        <div class="xl:overflow-clip xl:rounded-xl xl:border xl:border-primary/20 xl:bg-dark">
          <div class="admin-user-grid admin-user-grid--head gap-4 border-b border-primary/20 px-4 py-2.5 text-[11px] font-semibold uppercase tracking-wider text-light/40">
            <SortableHeader
              :label="t('admin.users.columns.user')"
              sort-key="name"
              :active-key="userList.sortKey.value"
              :dir="userList.sortDir.value"
              @sort="userList.toggleSort"
            />
            <SortableHeader
              :label="t('admin.users.columns.jmbag')"
              sort-key="jmbag"
              :active-key="userList.sortKey.value"
              :dir="userList.sortDir.value"
              @sort="userList.toggleSort"
            />
            <span>{{ t('admin.users.columns.institution') }}</span>
            <span>{{ t('admin.users.columns.mentor') }}</span>
            <span>{{ t('admin.users.columns.coordinator') }}</span>
            <SortableHeader
              :label="t('admin.users.columns.role')"
              sort-key="role"
              :active-key="userList.sortKey.value"
              :dir="userList.sortDir.value"
              @sort="userList.toggleSort"
            />
            <span>{{ t('admin.users.columns.status') }}</span>
            <span></span>
          </div>

          <p v-if="users.length === 0" class="px-4 py-6 text-sm text-light/40">{{ t('admin.users.empty') }}</p>

          <div v-else class="space-y-2 xl:space-y-0 xl:divide-y xl:divide-hairline-soft">
            <div v-for="u in users" :key="u.id">
            <div class="flex items-start gap-3 rounded-2xl border border-hairline bg-dark-2 py-3.5 pl-4 pr-1.5 sm:bg-dark xl:hidden">
              <UserAvatar :name="u.name" :role="u.role" />
              <div class="min-w-0 flex-1">
                <div class="flex flex-wrap items-center gap-x-2 gap-y-1">
                  <p class="font-semibold text-light">{{ u.name }}</p>
                  <span class="whitespace-nowrap rounded-full border px-2 py-0.5 text-[10px] font-medium" :class="ROLE_CHIP_CLASS[u.role]">{{ t(`admin.users.role.${u.role}`) }}</span>
                </div>
                <p v-if="u.email" class="mt-0.5 break-all text-xs text-light/50">{{ u.email }}</p>
                <p class="mt-1.5 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-light/60">
                  <span v-if="u.jmbag" class="font-mono">{{ u.jmbag }}</span>
                  <span v-if="u.institutionName">{{ u.institutionName }}</span>
                  <span v-if="u.coordinatorName">{{ t('admin.users.columns.coordinator') }}: <span class="text-light/80">{{ u.coordinatorName }}</span></span>
                  <span v-if="u.mentor">{{ t('admin.users.columns.mentor') }}: <span class="text-light/80">{{ u.mentor }}</span></span>
                </p>
                <p v-if="!u.email || (u.coordinatorRequestStatus === 'Pending' && u.role === userRole.Student)" class="mt-2 flex flex-wrap gap-1.5">
                  <span v-if="!u.email" class="rounded-full border border-hairline bg-fill-soft px-2 py-0.5 text-[10px] font-medium text-light/60">{{ t('admin.users.status.unregistered') }}</span>
                  <span
                    v-if="u.coordinatorRequestStatus === 'Pending' && u.role === userRole.Student"
                    class="rounded-full border border-warning-text/35 bg-warning-fill px-2 py-0.5 text-[10px] font-medium text-warning-text"
                  >{{ t('admin.users.coordinatorRequest') }}</span>
                </p>
              </div>
              <button type="button" class="btn-icon -mt-1 h-10 w-10 shrink-0" :aria-label="t('common.moreActions')" @click="sheetUser = u">
                <EllipsisVerticalIcon class="h-5 w-5" />
              </button>
            </div>

            <div class="admin-user-grid gap-x-4 px-4 py-3 text-sm transition hover:bg-dark-2">
              <div class="au-user flex min-w-0 items-center gap-3">
                <UserAvatar :name="u.name" :role="u.role" />
                <div class="min-w-0">
                  <p class="truncate font-medium text-light" :title="u.name">{{ u.name }}</p>
                  <p class="truncate text-xs text-light/40" :title="u.email || undefined">{{ u.email || '—' }}</p>
                </div>
              </div>

              <span class="au-jmbag whitespace-nowrap font-mono text-xs text-light/70">
                <span class="au-label">{{ t('admin.users.columns.jmbag') }}</span>{{ u.jmbag || '—' }}
              </span>

              <span class="au-institution min-w-0 truncate text-light/70" :title="u.institutionName ? [u.institutionName, u.institutionCity].filter(Boolean).join(', ') : undefined">
                <span class="au-label">{{ t('admin.users.columns.institution') }}</span>{{ u.institutionName || '—' }}
              </span>

              <span class="au-mentor min-w-0 truncate text-light/70" :title="u.mentor || undefined">
                <span class="au-label">{{ t('admin.users.columns.mentor') }}</span>{{ u.mentor || '—' }}
              </span>
              <span class="au-coordinator min-w-0 truncate text-light/70" :title="u.coordinatorName || undefined">
                <span class="au-label">{{ t('admin.users.columns.coordinator') }}</span>{{ u.coordinatorName || '—' }}
              </span>

              <span class="au-role">
                <span
                  class="whitespace-nowrap rounded-full border px-2.5 py-0.5 text-[11px] font-medium"
                  :class="ROLE_CHIP_CLASS[u.role]"
                >{{ t(`admin.users.role.${u.role}`) }}</span>
              </span>

              <div class="au-status min-w-0">
                <span class="flex items-center gap-2 text-xs">
                  <span
                    class="h-1.5 w-1.5 shrink-0 rounded-full"
                    :class="u.email ? 'bg-success' : 'bg-warning'"
                  ></span>
                  <span :class="u.email ? 'text-light/70' : 'text-light/50'">
                    {{ u.email ? t('admin.users.statusActive') : t('admin.users.status.unregistered') }}
                  </span>
                </span>
                <span
                  v-if="u.coordinatorRequestStatus === 'Pending' && u.role === userRole.Student"
                  class="mt-1 inline-block whitespace-nowrap rounded-full border border-warning-text/35 bg-warning-fill px-2 py-0.5 text-[10px] font-medium text-warning-text"
                >{{ t('admin.users.coordinatorRequest') }}</span>
              </div>

              <div class="au-actions flex items-center justify-end gap-1">
                <button
                  v-if="u.id !== auth.user?.id"
                  type="button"
                  class="btn-icon"
                  :title="t('admin.users.changeRole')"
                  :aria-label="t('admin.users.changeRole')"
                  @click="openRoleDialog(u)"
                >
                  <ShieldUserIcon class="h-4 w-4" />
                </button>
                <button
                  type="button"
                  class="btn-icon"
                  :title="t('admin.users.editUser')"
                  :aria-label="t('admin.users.editUser')"
                  @click="openEditDialog(u)"
                >
                  <SquarePenIcon class="h-4 w-4" />
                </button>
              </div>
            </div>
            </div>
          </div>
        </div>

        <Pagination
          :page="userList.page.value"
          :total-pages="userList.totalPages.value"
          :total="userList.totalCount.value"
          :per-page="userList.pageSize"
          @update:page="userList.page.value = $event"
        />
      </template>
    </section>


    <!-- Edit user modal -->
    <AdminEditUserModal
      v-if="editingUser"
      :user="editingUser"
      :coordinators="coordinatorsQuery.data.value ?? []"
      :institutions="institutionsQuery.data.value ?? []"
      @close="editingUser = null"
      @saved="onUserSaved"
    />

    <!-- Change role modal -->
    <AdminChangeRoleModal
      v-if="roleChangeUser"
      :user="roleChangeUser"
      @close="roleChangeUser = null"
      @saved="onRoleSaved"
    />

    <ActionSheet
      v-if="sheetUser"
      :title="sheetUser.name"
      :subtitle="sheetUser.email ?? undefined"
      :actions="userActions(sheetUser)"
      @close="sheetUser = null"
    />
    <div class="grid items-start gap-4 sm:gap-6 xl:grid-cols-2">
      <CoordinatorWhitelistSection />
      <CoordinatorRequestsSection id="coordinator-requests" class="scroll-mt-20" />
    </div>
  </div>
</template>

<style scoped>
.admin-user-grid {
  display: none;
}
.au-label { display: none; }
@media (min-width: 1280px) {
  .admin-user-grid {
    display: grid;
    grid-template-columns:
      minmax(180px, 1.6fr) 96px minmax(70px, 0.8fr) minmax(90px, 1fr)
      minmax(100px, 1fr) 100px minmax(110px, 0.8fr) 96px;
    align-items: center;
  }
}
</style>

<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { adminService, type CoordinatorRequestResponse } from '@/services/admin.service'
import Pagination from '@/components/common/Pagination.vue'
import ErrorAlert from '@/components/common/ErrorAlert.vue'
import { useListQuery } from '@/composables/useListQuery'
import { useRefreshAfterUserChange } from '@/queries/admin.queries'
import { queryKeys } from '@/queries/keys'
import UserAvatar from '@/components/common/UserAvatar.vue'
import { userRole } from '@/utils/userRole'
import { CheckIcon, CircleCheckIcon, UserPlusIcon, XIcon } from '@lucide/vue'

/** Students asking to become coordinators: approve (role change) or reject. */
const { t } = useI18n()
const refreshAfterUserChange = useRefreshAfterUserChange()
const actionLoadingId = ref<number | null>(null)

const requestList = useListQuery<CoordinatorRequestResponse>({
  key: queryKeys.coordinatorRequests,
  fetch: (params, signal) => adminService.getCoordinatorRequests(params, signal),
  pageSize: 10,
  defaultSort: 'name',
  syncToUrl: 'requests',
})

async function decide(userId: number, approve: boolean) {
  actionLoadingId.value = userId
  try {
    await adminService.decideCoordinatorRequest(userId, approve ? 'Approved' : 'Rejected')
    await refreshAfterUserChange()
  } finally {
    actionLoadingId.value = null
  }
}
</script>

<template>
<section class="flex flex-col rounded-2xl border border-primary/20 bg-dark-2 p-4 sm:p-6">
  <header class="mb-4 flex items-center gap-3">
    <span class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl" :class="requestList.totalCount.value ? 'bg-warning-fill text-warning-text' : 'bg-fill-soft text-light/50'">
      <UserPlusIcon class="h-5 w-5" />
    </span>
    <div class="min-w-0">
      <h2 class="text-base font-semibold text-light">
        {{ t('admin.requests.title') }}
        <span v-if="requestList.totalCount.value" class="ml-1.5 inline-block rounded-full bg-warning-fill px-2 py-0.5 align-middle text-xs font-semibold text-warning-text">{{ requestList.totalCount.value }}</span>
      </h2>
    </div>
  </header>

  <div v-if="requestList.isPending.value" class="space-y-2">
    <div v-for="i in 2" :key="i" class="h-16 animate-pulse rounded-xl bg-dark"></div>
  </div>
  <ErrorAlert v-else-if="requestList.error.value" :error="requestList.error.value" @retry="requestList.refetch()" />
  <div v-else-if="requestList.items.value.length === 0" class="flex flex-1 flex-col items-center justify-center rounded-xl border border-dashed border-hairline px-4 py-8 text-center">
    <CircleCheckIcon class="h-7 w-7 text-success-text/70" />
    <p class="mt-2 text-sm text-light/50">{{ t('admin.requests.empty') }}</p>
  </div>
  <ul v-else class="space-y-2">
    <li
      v-for="req in requestList.items.value"
      :key="req.id"
      class="flex flex-col gap-3 rounded-xl bg-dark p-3 sm:flex-row sm:items-center"
    >
      <div class="flex min-w-0 flex-1 items-center gap-3">
        <UserAvatar :name="req.name" :role="userRole.Student" />
        <div class="min-w-0">
          <p class="truncate text-sm font-medium text-light">{{ req.name }}</p>
          <p class="truncate text-xs text-light/50">{{ req.email }}</p>
          <p v-if="req.institutionName" class="truncate text-xs text-light/40">{{ req.institutionName }}</p>
        </div>
      </div>
      <div class="grid shrink-0 grid-cols-2 gap-2 sm:flex">
        <button type="button" class="btn btn-secondary btn-sm" :disabled="actionLoadingId === req.id" @click="decide(req.id, false)">
          <XIcon class="h-3.5 w-3.5" />
          {{ t('admin.requests.reject') }}
        </button>
        <button type="button" class="btn btn-primary btn-sm" :disabled="actionLoadingId === req.id" @click="decide(req.id, true)">
          <CheckIcon class="h-3.5 w-3.5" />
          {{ t('admin.requests.approve') }}
        </button>
      </div>
    </li>
  </ul>
  <Pagination
    :page="requestList.page.value"
    :total-pages="requestList.totalPages.value"
    :total="requestList.totalCount.value"
    :per-page="requestList.pageSize"
    @update:page="requestList.page.value = $event"
  />
</section>
</template>

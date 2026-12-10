<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQueryClient } from '@tanstack/vue-query'
import { adminService, type CoordinatorWhitelistEntryResponse } from '@/services/admin.service'
import Pagination from '@/components/common/Pagination.vue'
import ErrorAlert from '@/components/common/ErrorAlert.vue'
import { useConfirm } from '@/composables/useConfirm'
import { useNotification } from '@/composables/useNotification'
import { useListQuery } from '@/composables/useListQuery'
import { queryKeys } from '@/queries/keys'
import { describeApiError } from '@/utils/apiError'
import { MailCheckIcon, MailIcon, PlusIcon, XIcon } from '@lucide/vue'

/** Emails that become coordinators on their first login. */
const { t } = useI18n()
const { confirm } = useConfirm()
const { notifySuccess } = useNotification()
const queryClient = useQueryClient()

const newEmail = ref('')
const addingEmail = ref(false)
const errorMessage = ref<string | null>(null)
const whitelistActionEmail = ref<string | null>(null)

const whitelistList = useListQuery<CoordinatorWhitelistEntryResponse>({
  key: queryKeys.coordinatorWhitelist,
  fetch: (params, signal) => adminService.getCoordinatorWhitelist(params, signal),
  pageSize: 10,
  defaultSort: 'email',
  syncToUrl: 'whitelist',
})

const refreshWhitelist = () => queryClient.invalidateQueries({ queryKey: queryKeys.coordinatorWhitelist })

async function addEmail() {
  errorMessage.value = null
  const email = newEmail.value.trim()
  if (!email) return
  addingEmail.value = true
  try {
    await adminService.addToWhitelist(email)
    notifySuccess(t('common.created.whitelist'))
    newEmail.value = ''
    await refreshWhitelist()
  } catch (e: unknown) {
    errorMessage.value = describeApiError(e).message
  } finally {
    addingEmail.value = false
  }
}

async function removeEmail(email: string) {
  if (!await confirm({ title: t('admin.whitelist.removeConfirm') })) return
  whitelistActionEmail.value = email
  try {
    await adminService.removeFromWhitelist(email)
    await refreshWhitelist()
  } finally {
    whitelistActionEmail.value = null
  }
}
</script>

<template>
<section class="flex flex-col rounded-2xl border border-primary/20 bg-dark-2 p-4 sm:p-6">
  <header class="mb-4 flex items-center gap-3">
    <span class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-primary-fill text-primary-text">
      <MailCheckIcon class="h-5 w-5" />
    </span>
    <div class="min-w-0">
      <h2 class="text-base font-semibold text-light">
        {{ t('admin.whitelist.title') }}
        <span v-if="whitelistList.totalCount.value" class="ml-1.5 inline-block rounded-full bg-fill px-2 py-0.5 align-middle text-xs font-semibold text-light/60">{{ whitelistList.totalCount.value }}</span>
      </h2>
    </div>
  </header>

  <form class="mb-4 flex gap-2" @submit.prevent="addEmail">
    <div class="relative min-w-0 flex-1">
      <MailIcon class="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-light/40" aria-hidden="true" />
      <input
        v-model="newEmail"
        type="email"
        :placeholder="t('admin.whitelist.emailPlaceholder')"
        :aria-label="t('admin.whitelist.emailPlaceholder')"
        class="w-full rounded-xl border border-primary/20 bg-dark py-2.5 pl-9 pr-3 text-sm text-light placeholder:text-light/40 focus:border-primary focus:outline-none"
      />
    </div>
    <button type="submit" class="btn btn-primary shrink-0" :disabled="addingEmail || !newEmail.trim()">
      <PlusIcon class="h-4 w-4" />
      <span class="max-sm:hidden">{{ addingEmail ? t('common.loading') : t('admin.whitelist.add') }}</span>
    </button>
  </form>

  <p v-if="errorMessage" class="mb-4 rounded-xl border border-danger-text/35 bg-danger-fill px-4 py-3 text-sm text-danger-text">
    {{ errorMessage }}
  </p>

  <div v-if="whitelistList.isPending.value" class="space-y-2">
    <div v-for="i in 3" :key="i" class="h-11 animate-pulse rounded-xl bg-dark"></div>
  </div>
  <ErrorAlert v-else-if="whitelistList.error.value" :error="whitelistList.error.value" @retry="whitelistList.refetch()" />
  <div v-else-if="whitelistList.items.value.length === 0" class="flex flex-1 flex-col items-center justify-center rounded-xl border border-dashed border-hairline px-4 py-8 text-center">
    <MailIcon class="h-7 w-7 text-light/30" />
    <p class="mt-2 text-sm text-light/50">{{ t('admin.whitelist.empty') }}</p>
  </div>
  <ul v-else class="divide-y divide-hairline-soft overflow-hidden rounded-xl bg-dark">
    <li v-for="entry in whitelistList.items.value" :key="entry.id" class="flex items-center gap-3 py-1.5 pl-3 pr-1.5">
      <MailIcon class="h-4 w-4 shrink-0 text-light/40" aria-hidden="true" />
      <p class="min-w-0 flex-1 break-all text-sm text-light">{{ entry.email }}</p>
      <button
        type="button"
        class="btn-icon btn-icon-danger h-9 w-9 shrink-0"
        :disabled="whitelistActionEmail === entry.email"
        :title="t('admin.whitelist.remove')"
        :aria-label="`${t('admin.whitelist.remove')}: ${entry.email}`"
        @click="removeEmail(entry.email)"
      >
        <XIcon class="h-4 w-4" />
      </button>
    </li>
  </ul>
  <Pagination
    :page="whitelistList.page.value"
    :total-pages="whitelistList.totalPages.value"
    :total="whitelistList.totalCount.value"
    :per-page="whitelistList.pageSize"
    @update:page="whitelistList.page.value = $event"
  />
</section>
</template>

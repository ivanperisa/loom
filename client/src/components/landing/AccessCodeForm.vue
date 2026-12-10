<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { parseAccessToken } from '@/utils/accessLink'

/** Opens an exchange from an access code or a pasted access link. */
const emit = defineEmits<{ cancel: [] }>()
const router = useRouter()
const { t } = useI18n()

const accessCode = ref('')
const accessError = ref(false)

function openAccess() {
  const token = parseAccessToken(accessCode.value)
  if (!token) {
    accessError.value = true
    return
  }
  accessError.value = false
  router.push(`/access/${token}`)
}
</script>

<template>
  <form @submit.prevent="openAccess">
    <div class="mb-1.5 flex items-center justify-between">
      <label for="access-code" class="text-xs font-medium text-light/60">{{ t('landing.accessUidLabel') }}</label>
      <button type="button" class="text-xs font-medium text-light/40 transition hover:text-light/70" @click="emit('cancel')">
        {{ t('common.cancel') }}
      </button>
    </div>
    <div class="flex gap-2">
      <input
        id="access-code"
        v-model="accessCode"
        type="text"
        :placeholder="t('landing.accessUidPlaceholder')"
        class="min-w-0 flex-1 rounded-lg border border-primary/30 bg-dark px-4 py-2.5 text-sm text-light placeholder:text-light/40 focus:border-primary focus:outline-none"
        @input="accessError = false"
      />
      <button type="submit" class="btn btn-primary btn-lg shrink-0">
        {{ t('landing.accessUidButton') }}
      </button>
    </div>
    <p v-if="accessError" class="mt-2 text-xs text-danger-text">{{ t('landing.accessUidError') }}</p>
  </form>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { SlidersHorizontalIcon } from '@lucide/vue'

defineProps<{ activeCount: number }>()
const { t } = useI18n()
const open = ref(false)
</script>

<template>
  <button
    type="button"
    class="btn btn-secondary shrink-0 sm:hidden"
    :aria-expanded="open"
    @click="open = !open"
  >
    <SlidersHorizontalIcon class="h-4 w-4" />
    {{ t('common.filters') }}
    <span v-if="activeCount" class="rounded-full bg-primary px-1.5 text-[11px] font-bold leading-4 text-white">{{ activeCount }}</span>
  </button>
  <div :class="open ? 'flex w-full basis-full flex-col gap-2 sm:contents' : 'hidden sm:contents'">
    <slot />
  </div>
</template>

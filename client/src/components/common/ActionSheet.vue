<script setup lang="ts">
import { onBeforeUnmount, onMounted, type Component } from 'vue'
import { useI18n } from 'vue-i18n'

export interface SheetAction {
  label: string
  icon?: Component
  danger?: boolean
  disabled?: boolean
  run: () => void
}

defineProps<{ title: string; subtitle?: string; actions: SheetAction[]; note?: string }>()
const emit = defineEmits<{ close: [] }>()
const { t } = useI18n()

function onKey(e: KeyboardEvent) {
  if (e.key === 'Escape') emit('close')
}
onMounted(() => document.addEventListener('keydown', onKey))
onBeforeUnmount(() => document.removeEventListener('keydown', onKey))

function pick(action: SheetAction) {
  emit('close')
  action.run()
}
</script>

<template>
  <Teleport to="body">
    <div class="fixed inset-0 z-50 flex items-end bg-black/50 backdrop-blur-[2px]" @click.self="emit('close')">
      <div class="sheet w-full rounded-t-3xl border-t border-hairline bg-dark-2 px-3 pt-2" role="dialog" aria-modal="true" :aria-label="title">
        <div class="mx-auto mb-3 h-1 w-10 rounded-full bg-light/20" aria-hidden="true"></div>
        <div class="px-3 pb-3">
          <p class="truncate font-semibold text-light">{{ title }}</p>
          <p v-if="subtitle" class="truncate text-xs text-light/50">{{ subtitle }}</p>
        </div>
        <p v-if="note" class="mx-3 mb-3 text-sm text-light/50">{{ note }}</p>
        <div v-if="actions.length" class="overflow-hidden rounded-2xl bg-dark">
          <button
            v-for="(action, i) in actions"
            :key="i"
            type="button"
            class="flex w-full items-center gap-3 px-4 py-3.5 text-left text-[15px] transition active:bg-dark-2 disabled:opacity-40"
            :class="[action.danger ? 'text-danger-text' : 'text-light', i > 0 ? 'border-t border-hairline-soft' : '']"
            :disabled="action.disabled"
            @click="pick(action)"
          >
            <component :is="action.icon" v-if="action.icon" class="h-[18px] w-[18px] shrink-0 opacity-80" />
            {{ action.label }}
          </button>
        </div>
        <button type="button" class="mt-2 w-full rounded-2xl bg-dark py-3.5 text-[15px] font-semibold text-light active:bg-dark-2" @click="emit('close')">
          {{ t('common.cancel') }}
        </button>
      </div>
    </div>
  </Teleport>
</template>

<style scoped>
.sheet {
  padding-bottom: calc(0.75rem + env(safe-area-inset-bottom));
  animation: sheet-in 220ms cubic-bezier(0.32, 0.72, 0, 1);
}
@keyframes sheet-in {
  from { transform: translateY(100%); }
}
@media (prefers-reduced-motion: reduce) {
  .sheet { animation: none; }
}
</style>

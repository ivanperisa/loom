<script setup lang="ts" generic="K extends string">
import { ref } from 'vue'
import { CheckIcon, LockIcon } from '@lucide/vue'

/** Optional state marker for tabs that are stages of one process: a tick when done, a lock when not open yet,
 * an orange dot on the stage that is up now (its hint is the tooltip). */
export type TabStepState = 'todo' | 'current' | 'done' | 'locked'

/**
 * Accessible tabs (WAI-ARIA tablist): arrow keys, Home and End move between tabs, only the active tab is in the
 * tab order. Pair each panel with `role="tabpanel"`, `:id="tabPanelId(idPrefix, key)"` and
 * `:aria-labelledby="tabId(idPrefix, key)"`.
 */
const props = withDefaults(
  defineProps<{
    tabs: { key: K; label: string; state?: TabStepState; hint?: string; shortLabel?: string }[]
    /** Unique per page: tab and panel ids are built from it. */
    idPrefix: string
    variant?: 'underline' | 'pill'
    label?: string
  }>(),
  { variant: 'underline', label: undefined },
)
const active = defineModel<K>({ required: true })

const buttons = ref<HTMLButtonElement[]>([])

function move(from: number, step: number | 'first' | 'last') {
  const count = props.tabs.length
  const to = step === 'first' ? 0 : step === 'last' ? count - 1 : (from + step + count) % count
  const tab = props.tabs[to]
  if (!tab) return
  active.value = tab.key
  buttons.value[to]?.focus()
}
</script>

<script lang="ts">
export const tabId = (prefix: string, key: string) => `${prefix}-tab-${key}`
export const tabPanelId = (prefix: string, key: string) => `${prefix}-panel-${key}`
</script>

<template>
  <div
    role="tablist"
    :aria-label="label"
    :class="variant === 'pill' ? 'flex gap-1 rounded-xl border border-primary/20 bg-dark-2 p-1' : 'flex min-w-0 max-sm:w-full sm:overflow-x-auto'"
  >
    <button
      v-for="(tab, index) in tabs"
      :id="tabId(idPrefix, tab.key)"
      :key="tab.key"
      ref="buttons"
      type="button"
      role="tab"
      :aria-selected="active === tab.key"
      :aria-controls="tabPanelId(idPrefix, tab.key)"
      :tabindex="active === tab.key ? 0 : -1"
      :title="tab.hint"
      :class="
        variant === 'pill'
          ? ['flex-1 rounded-lg px-4 py-2 text-sm font-medium transition', active === tab.key ? 'bg-primary-strong text-white' : 'text-light/60 hover:text-light']
          : [
              'flex items-center border-b-2 font-semibold transition max-sm:flex-1 max-sm:flex-col max-sm:justify-center max-sm:gap-1 max-sm:px-1 max-sm:pb-2 max-sm:pt-1.5 max-sm:whitespace-nowrap max-sm:text-[13px] sm:shrink-0 sm:gap-2 sm:whitespace-nowrap sm:px-4 sm:py-2.5 sm:text-sm',
              active === tab.key ? 'border-primary text-primary-active-text' : 'border-transparent hover:text-primary-text',
              active !== tab.key && tab.state === 'locked' ? 'text-light/40' : active !== tab.key ? 'text-light/60' : '',
            ]
      "
      @click="active = tab.key"
      @keydown.right.prevent="move(index, 1)"
      @keydown.left.prevent="move(index, -1)"
      @keydown.home.prevent="move(index, 'first')"
      @keydown.end.prevent="move(index, 'last')"
    >
      <span
        v-if="tab.state === 'done' || tab.state === 'locked' || tab.state === 'current'"
        class="flex h-5 w-5 shrink-0 items-center justify-center rounded-full"
        :class="
          tab.state === 'done'
            ? 'bg-success-fill text-success-text'
            : tab.state === 'current'
              ? 'bg-primary-fill text-primary-text'
              : 'bg-fill-soft text-light/40'
        "
        aria-hidden="true"
      >
        <CheckIcon v-if="tab.state === 'done'" class="h-3 w-3" :stroke-width="3" />
        <LockIcon v-else-if="tab.state === 'locked'" class="h-2.5 w-2.5" :stroke-width="3" />
        <span v-else class="h-2 w-2 animate-pulse rounded-full bg-primary motion-reduce:animate-none"></span>
      </span>
      <template v-if="tab.shortLabel && variant !== 'pill'">
        <span class="sm:hidden">{{ tab.shortLabel }}</span>
        <span class="max-sm:hidden">{{ tab.label }}</span>
      </template>
      <template v-else>{{ tab.label }}</template>
      <span v-if="tab.hint" class="sr-only">({{ tab.hint }})</span>
    </button>
  </div>
</template>

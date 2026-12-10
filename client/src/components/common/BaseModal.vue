<script lang="ts">
// Module scope (shared by every BaseModal instance, not per-instance): with
// several modals stacked (e.g. a confirm dialog on top of another modal),
// only the topmost one should react to Escape/Tab. All instances' listeners
// sit on the same `document` node, so stopPropagation() alone can't stop an
// older sibling listener that already fired — see onKeydown below.
const modalStack: symbol[] = []
</script>

<script setup lang="ts">
import { onMounted, onBeforeUnmount, nextTick, ref } from 'vue'

withDefaults(
  defineProps<{
    labelledBy?: string
    maxWidth?: string
    zClass?: string
    closeOnBackdrop?: boolean
    /** 'drawer' slides in from the right at full height (history); 'dialog' is centred. */
    variant?: 'dialog' | 'drawer'
  }>(),
  { maxWidth: 'max-w-md', zClass: 'z-50', closeOnBackdrop: true, variant: 'dialog' },
)

const emit = defineEmits<{ close: [] }>()

const panel = ref<HTMLElement | null>(null)
let previouslyFocused: HTMLElement | null = null

const id = Symbol('modal')

const FOCUSABLE =
  'a[href],button:not([disabled]),input:not([disabled]),select:not([disabled]),textarea:not([disabled]),[tabindex]:not([tabindex="-1"])'

function focusables(): HTMLElement[] {
  return panel.value ? Array.from(panel.value.querySelectorAll<HTMLElement>(FOCUSABLE)) : []
}

function onKeydown(event: KeyboardEvent) {
  if (modalStack[modalStack.length - 1] !== id) return // not topmost — let it own the event

  if (event.key === 'Escape') {
    event.stopImmediatePropagation()
    emit('close')
    return
  }
  if (event.key !== 'Tab') return

  const items = focusables()
  if (items.length === 0) {
    event.preventDefault()
    return
  }
  const first = items[0]!
  const last = items[items.length - 1]!
  const active = document.activeElement as HTMLElement | null

  // Wrap focus at both ends so Tab can never escape the dialog.
  if (event.shiftKey && (active === first || !panel.value?.contains(active))) {
    event.preventDefault()
    last.focus()
  } else if (!event.shiftKey && active === last) {
    event.preventDefault()
    first.focus()
  }
}

onMounted(async () => {
  previouslyFocused = document.activeElement as HTMLElement | null
  modalStack.push(id)
  // Capture phase: a nested dialog closes before its parent sees the Escape.
  document.addEventListener('keydown', onKeydown, true)
  await nextTick()
  ;(focusables()[0] ?? panel.value)?.focus()
})

onBeforeUnmount(() => {
  document.removeEventListener('keydown', onKeydown, true)
  modalStack.splice(modalStack.indexOf(id), 1)
  previouslyFocused?.focus()
})
</script>

<template>
  <Teleport to="body">
    <div
      class="fixed inset-0 flex bg-black/50 backdrop-blur-sm"
      :class="[zClass, variant === 'drawer' ? 'justify-end' : 'items-end justify-center sm:items-center sm:px-4']"
      @mousedown.self="closeOnBackdrop && emit('close')"
    >
      <div
        ref="panel"
        role="dialog"
        aria-modal="true"
        :aria-labelledby="labelledBy"
        tabindex="-1"
        class="w-full bg-dark-2 shadow-2xl focus:outline-none"
        :class="
          variant === 'drawer'
            ? 'h-full max-w-[480px] border-primary/20 sm:border-l'
            : [
                'modal-sheet max-h-[92dvh] overflow-y-auto rounded-t-2xl border-t border-primary/20 sm:max-h-none sm:overflow-visible sm:rounded-2xl sm:border',
                maxWidth,
              ]
        "
      >
        <slot />
      </div>
    </div>
  </Teleport>
</template>

<style scoped>
.modal-sheet {
  padding-bottom: env(safe-area-inset-bottom);
}
@media (min-width: 640px) {
  .modal-sheet { padding-bottom: 0; }
}
</style>

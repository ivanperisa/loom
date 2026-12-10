<script setup lang="ts">
defineProps<{
  homeProfileName: string
}>()
</script>

<template>
  <div class="mb-4 flex flex-wrap items-center justify-between gap-2 sm:grid sm:min-h-[38px] sm:grid-cols-[1fr_minmax(0,auto)_1fr] sm:gap-3">
    <div v-if="$slots.left" class="flex items-center gap-2 max-sm:contents sm:col-start-1 sm:row-start-1">
      <slot name="left" />
    </div>
    <h2 class="text-sm font-semibold text-light/80 max-sm:sr-only sm:col-start-2 sm:row-start-1 sm:truncate sm:text-center" :title="homeProfileName">
      {{ homeProfileName }}
    </h2>
    <div v-if="$slots.right" class="ml-auto flex gap-2 sm:col-start-3 sm:row-start-1 sm:ml-0 sm:justify-end">
      <slot name="right" />
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'

const props = withDefaults(defineProps<{ name: string; role: string; size?: 'sm' | 'md' }>(), { size: 'sm' })

const PALETTE = [
  'bg-[#fde2cf] text-[#9a3412] [[data-theme=dark]_&]:bg-[#9a3412]/30 [[data-theme=dark]_&]:text-[#fdba74]',
  'bg-[#dbeafe] text-[#1e40af] [[data-theme=dark]_&]:bg-[#1e40af]/35 [[data-theme=dark]_&]:text-[#93c5fd]',
  'bg-[#dcfce7] text-[#166534] [[data-theme=dark]_&]:bg-[#166534]/35 [[data-theme=dark]_&]:text-[#86efac]',
  'bg-[#f3e8ff] text-[#6b21a8] [[data-theme=dark]_&]:bg-[#6b21a8]/35 [[data-theme=dark]_&]:text-[#d8b4fe]',
  'bg-[#fef9c3] text-[#854d0e] [[data-theme=dark]_&]:bg-[#854d0e]/35 [[data-theme=dark]_&]:text-[#fde047]',
  'bg-[#ffe4e6] text-[#9f1239] [[data-theme=dark]_&]:bg-[#9f1239]/35 [[data-theme=dark]_&]:text-[#fda4af]',
  'bg-[#ccfbf1] text-[#115e59] [[data-theme=dark]_&]:bg-[#115e59]/40 [[data-theme=dark]_&]:text-[#5eead4]',
  'bg-[#e0e7ff] text-[#3730a3] [[data-theme=dark]_&]:bg-[#3730a3]/35 [[data-theme=dark]_&]:text-[#a5b4fc]',
]

const initials = computed(() => {
  const parts = props.name
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((value) => value[0]?.toUpperCase() ?? '')
    .join('')
  return parts || 'U'
})

const colorClass = computed(() => {
  if (!props.role) return 'bg-fill-soft text-light/70'
  let hash = 0
  for (const ch of props.name) hash = (hash * 31 + ch.charCodeAt(0)) | 0
  return PALETTE[Math.abs(hash) % PALETTE.length]
})

const sizeClass = computed(() => (props.size === 'md' ? 'h-10 w-10 text-sm' : 'h-9 w-9 text-xs'))
</script>

<template>
  <span
    class="flex shrink-0 items-center justify-center rounded-full font-bold"
    :class="[sizeClass, colorClass]"
    aria-hidden="true"
  >{{ initials }}</span>
</template>

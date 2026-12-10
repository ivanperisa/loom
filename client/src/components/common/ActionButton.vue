<script setup lang="ts">
withDefaults(defineProps<{
  variant?: 'outline' | 'solid'
  size?: 'sm' | 'md'
}>(), {
  variant: 'outline',
  size: 'sm',
})
</script>

<template>
  <button type="button" :class="['btn', variant === 'solid' ? 'btn-primary' : 'btn-secondary', size === 'sm' ? 'btn-sm' : '']">
    <slot />
  </button>
</template>

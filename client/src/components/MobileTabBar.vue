<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useNavItems } from '@/composables/useNavItems'

const { t } = useI18n()
const { items, isActive } = useNavItems()
</script>

<template>
  <template v-if="items.length">
    <div class="mobile-tabbar-spacer md:hidden" aria-hidden="true"></div>
    <nav
      class="mobile-tabbar fixed inset-x-0 bottom-0 z-40 border-t border-hairline bg-dark/95 backdrop-blur md:hidden"
      :aria-label="t('nav.main')"
    >
      <ul class="mx-auto flex max-w-md items-stretch justify-around px-2">
        <li v-for="item in items" :key="item.to" class="flex-1">
          <RouterLink
            :to="item.to"
            class="flex flex-col items-center gap-1 rounded-xl px-2 pb-1.5 pt-2 text-[11px] font-semibold transition active:scale-95"
            :class="isActive(item) ? 'text-primary-active-text' : 'text-light/55'"
            :aria-current="isActive(item) ? 'page' : undefined"
          >
            <span
              class="flex h-7 w-12 items-center justify-center rounded-full transition"
              :class="isActive(item) ? 'bg-primary/15' : ''"
            >
              <component :is="item.icon" class="h-5 w-5" :stroke-width="isActive(item) ? 2.4 : 2" />
            </span>
            <span class="max-w-full truncate">{{ item.label }}</span>
          </RouterLink>
        </li>
      </ul>
    </nav>
  </template>
</template>

<style scoped>
.mobile-tabbar {
  padding-bottom: env(safe-area-inset-bottom);
}
.mobile-tabbar-spacer {
  height: calc(4.25rem + env(safe-area-inset-bottom));
}
</style>

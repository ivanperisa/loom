<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth.store'
import { useTheme } from '@/composables/useTheme'
import LocaleSwitcher from '@/components/common/LocaleSwitcher.vue'
import UserAvatar from '@/components/common/UserAvatar.vue'
import { ExternalLinkIcon, LogOutIcon, MoonIcon, SettingsIcon, SunIcon } from '@lucide/vue'
import { useNavItems } from '@/composables/useNavItems'
import { ROLE_CHIP_CLASS } from '@/utils/roleColors'

/** Someone on an access link: no account, so the menu offers sign-up instead of the account actions. */
const props = defineProps<{ guest?: boolean }>()

const authStore = useAuthStore()
const { t } = useI18n()
const route = useRoute()
const { theme, toggleTheme } = useTheme()

const dropdownOpen = ref(false)
const avatarRef = ref<HTMLElement | null>(null)

function onDocClick(e: MouseEvent) {
  if (!avatarRef.value?.contains(e.target as Node)) dropdownOpen.value = false
}

const avatarButton = ref<HTMLButtonElement | null>(null)

function onKeydown(e: KeyboardEvent) {
  if (e.key !== 'Escape') return
  if (dropdownOpen.value) {
    dropdownOpen.value = false
    avatarButton.value?.focus()
  }
}

onMounted(() => {
  document.addEventListener('mousedown', onDocClick)
  document.addEventListener('keydown', onKeydown)
})
onUnmounted(() => {
  document.removeEventListener('mousedown', onDocClick)
  document.removeEventListener('keydown', onKeydown)
})

watch(
  () => route.fullPath,
  () => {
    dropdownOpen.value = false
  },
)

const displayName = computed(() => props.guest ? t('exchangeAccess.guest') : authStore.user?.name?.trim() || t('common.user'))
const showAccountLinks = computed(() => !props.guest && authStore.isOnboarded)
const displayEmail = computed(() => props.guest ? t('exchangeAccess.readOnlyNotice') : authStore.user?.email?.trim() || t('common.na'))
const homeRoute = computed(() => props.guest ? '/' : authStore.canActAsCoordinator ? '/coordinator' : '/home')

const { items: allNavItems, isActive } = useNavItems(props.guest)
const navItems = computed(() => allNavItems.value.filter((item) => !item.personal))

function toggleDropdown() {
  dropdownOpen.value = !dropdownOpen.value
}

function logout() {
  dropdownOpen.value = false
  authStore.logout()
}

</script>

<template>
  <header class="sticky top-0 z-50 w-full border-b border-primary/40 bg-dark/95 backdrop-blur">
    <div class="page-container flex h-14 items-center justify-between !py-0 md:h-16">
      <div class="flex items-center gap-3 md:gap-8">
        <RouterLink :to="homeRoute" class="text-lg font-bold text-primary-strong">
          {{ t('common.appName') }}
        </RouterLink>

        <nav v-if="navItems.length" class="hidden items-center gap-5 md:flex" :aria-label="t('nav.main')">
          <RouterLink
            v-for="item in navItems"
            :key="item.to"
            :to="item.to"
            class="nav-link"
            :class="{ 'nav-link--active': isActive(item) }"
            :aria-current="isActive(item) ? 'page' : undefined"
          >
            {{ item.label }}
          </RouterLink>
          <a href="https://ewp-dashboard.eu/" target="_blank" rel="noopener noreferrer" class="nav-link flex items-center gap-1">
            {{ t('nav.erasmusDashboard') }}
            <ExternalLinkIcon class="h-3 w-3 opacity-60" />
          </a>
        </nav>
      </div>

      <div class="flex items-center gap-3">
        <!-- Avatar + dropdown -->
        <div ref="avatarRef" class="relative">
          <button
            ref="avatarButton"
            type="button"
            class="rounded-full transition hover:ring-2 hover:ring-primary/40"
            :aria-expanded="dropdownOpen"
            aria-haspopup="true"
            :aria-label="displayName"
            :title="displayName"
            @click="toggleDropdown"
          >
            <UserAvatar :name="displayName" :role="guest ? '' : authStore.role ?? ''" size="md" />
          </button>

          <div
            v-if="dropdownOpen"
            class="absolute right-0 top-11 w-[min(16rem,calc(100vw-1.5rem))] md:top-12 rounded-xl border border-primary/40 bg-dark p-2 text-sm text-light shadow-lg shadow-black/40"
          >
            <div class="px-2 pb-1 pt-1.5">
              <div class="flex items-center justify-between gap-2">
                <p class="truncate font-semibold text-light" :title="displayName">{{ displayName }}</p>
                <span
                  v-if="!guest && authStore.role"
                  class="shrink-0 rounded-full border px-2 py-0.5 text-[10px] font-medium"
                  :class="ROLE_CHIP_CLASS[authStore.role]"
                >{{ t(`admin.users.role.${authStore.role}`) }}</span>
              </div>
              <p class="mt-0.5 text-xs text-light/50" :class="{ truncate: !guest }" :title="guest ? undefined : displayEmail">{{ displayEmail }}</p>
            </div>

            <template v-if="showAccountLinks">
              <div class="menu-divider"></div>
              <RouterLink to="/settings" class="menu-item hidden md:flex" :class="{ 'text-primary-active-text': route.path === '/settings' }">
                <SettingsIcon class="h-4 w-4" />
                {{ t('nav.settings') }}
              </RouterLink>
              <a href="https://ewp-dashboard.eu/" target="_blank" rel="noopener noreferrer" class="menu-item md:hidden">
                <ExternalLinkIcon class="h-4 w-4" />
                {{ t('nav.erasmusDashboard') }}
              </a>
            </template>

            <div class="menu-divider"></div>

            <LocaleSwitcher variant="list" />

            <button type="button" class="menu-item" @click="toggleTheme">
              <SunIcon v-if="theme === 'dark'" class="h-4 w-4" />
              <MoonIcon v-else class="h-4 w-4" />
              {{ theme === 'dark' ? t('common.lightTheme') : t('common.darkTheme') }}
            </button>

            <RouterLink v-if="guest" to="/" class="btn btn-primary mt-1 w-full">
              {{ t('exchangeAccess.registerCta') }}
            </RouterLink>
            <template v-else>
              <div class="menu-divider"></div>
              <button type="button" class="menu-item menu-item--danger" @click="logout">
                <LogOutIcon class="h-4 w-4" />
                {{ t('common.signOut') }}
              </button>
            </template>
          </div>
        </div>
      </div>
    </div>

  </header>
</template>

<style scoped>
.nav-link {
  border-bottom: 2px solid transparent;
  color: var(--color-light);
  font-weight: 600;
  padding-bottom: 2px;
  transition: color 0.2s ease, border-color 0.2s ease;
}
.nav-link:hover {
  color: var(--color-primary-light);
}
.nav-link--active {
  border-color: var(--color-primary);
  color: var(--color-primary-active-text);
}
</style>

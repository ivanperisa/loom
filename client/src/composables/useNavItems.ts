import { computed, type Component } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { HomeIcon, SettingsIcon, ShieldIcon, UsersIcon } from '@lucide/vue'
import { useAuthStore } from '@/stores/auth.store'

export interface NavItem {
  to: string
  label: string
  icon: Component
  /** Other paths that belong to this section (an exchange opened from the student list). */
  matches: string[]
  /** Desktop shows it in the avatar menu instead of the top bar (personal pages). */
  personal?: boolean
}

export function useNavItems(guest = false) {
  const authStore = useAuthStore()
  const { t } = useI18n()
  const route = useRoute()

  const items = computed<NavItem[]>(() => {
    if (guest || !authStore.isOnboarded) return []
    const list: NavItem[] = []
    if (authStore.isStudent) list.push({ to: '/home', label: t('nav.home'), icon: HomeIcon, matches: ['/home', '/exchange'] })
    if (authStore.canActAsCoordinator) list.push({ to: '/coordinator', label: t('nav.students'), icon: UsersIcon, matches: ['/coordinator', '/exchange'] })
    if (authStore.isAdmin) list.push({ to: '/admin', label: t('admin.title'), icon: ShieldIcon, matches: ['/admin'] })
    list.push({ to: '/settings', label: t('nav.settings'), icon: SettingsIcon, matches: ['/settings'], personal: true })
    return list
  })

  function isActive(item: NavItem) {
    return item.matches.some((m) => route.path === m || route.path.startsWith(`${m}/`))
  }

  return { items, isActive }
}

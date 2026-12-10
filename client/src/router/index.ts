import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth.store'
import { safeRedirect } from '@/utils/redirect'

declare module 'vue-router' {
  interface RouteMeta {
    /** Signed-in users only; others go to the landing page and come back after signing in. */
    requiresAuth: boolean
    /** Only after onboarding (role, institution, JMBAG). */
    requiresOnboarding?: boolean
    requiresCoordinator?: boolean
    requiresAdmin?: boolean
  }
}

// Data loads after the route renders, so wait until the page is tall enough to reach the saved position.
function waitForHeight(top: number, timeout = 2000): Promise<void> {
  return new Promise((resolve) => {
    const start = performance.now()
    const check = () => {
      if (document.documentElement.scrollHeight >= top + window.innerHeight || performance.now() - start > timeout) resolve()
      else requestAnimationFrame(check)
    }
    check()
  })
}

// The router only saves the position when the page is already hidden on unload, which a reload doesn't guarantee.
const RELOAD_SCROLL_KEY = 'loom:reload-scroll'
window.addEventListener('pagehide', () => {
  sessionStorage.setItem(RELOAD_SCROLL_KEY, JSON.stringify({ path: location.pathname + location.search, top: window.scrollY }))
})
function takeReloadScroll(fullPath: string): { left: number; top: number } | null {
  const raw = sessionStorage.getItem(RELOAD_SCROLL_KEY)
  sessionStorage.removeItem(RELOAD_SCROLL_KEY)
  if (!raw) return null
  try {
    const saved = JSON.parse(raw) as { path: string; top: number }
    return saved.path === fullPath.split('#')[0] && saved.top > 0 ? { left: 0, top: saved.top } : null
  } catch {
    return null
  }
}

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  // Reload and back/forward return to where you were; a new page starts at the top. Paging, searching or
  // switching tabs within the same page keeps the position.
  async scrollBehavior(to, from, savedPosition) {
    if (!from.matched.length) savedPosition = takeReloadScroll(to.fullPath) ?? savedPosition
    if (savedPosition) {
      await waitForHeight(savedPosition.top)
      return savedPosition
    }
    if (to.hash) return { el: to.hash, top: 80 }
    if (to.path === from.path && to.query.institution === from.query.institution) return false
    return { top: 0 }
  },
  routes: [
    {
      path: '/',
      component: () => import('@/views/LandingView.vue'),
      meta: { requiresAuth: false }
    },
    {
      // Opens an access link; works signed in (claim) or not (guest session).
      path: '/access/:token',
      component: () => import('@/views/AccessLinkView.vue'),
      meta: { requiresAuth: false }
    },
    {
      path: '/guest/exchange/:exchangeId',
      component: () => import('@/views/GuestExchangeView.vue'),
      meta: { requiresAuth: false }
    },
    {
      path: '/callback',
      component: () => import('@/views/CallbackView.vue'),
      meta: { requiresAuth: false }
    },
    {
      path: '/onboarding',
      component: () => import('@/views/OnboardingView.vue'),
      meta: { requiresAuth: true, requiresOnboarding: false }
    },
    {
      path: '/home',
      name: 'home',
      component: () => import('@/views/HomeView.vue'),
      meta: { requiresAuth: true, requiresOnboarding: true }
    },
    {
      path: '/exchange',
      component: () => import('@/views/ExchangeRedirectView.vue'),
      meta: { requiresAuth: true, requiresOnboarding: true }
    },
    {
      path: '/exchange/:exchangeId',
      component: () => import('@/views/ExchangeView.vue'),
      meta: { requiresAuth: true, requiresOnboarding: true }
    },
    {
      path: '/settings',
      component: () => import('@/views/SettingsView.vue'),
      meta: { requiresAuth: true, requiresOnboarding: true }
    },
    {
      path: '/coordinator',
      component: () => import('@/views/CoordinatorDashboard.vue'),
      meta: { requiresAuth: true, requiresOnboarding: true, requiresCoordinator: true }
    },
    {
      path: '/admin',
      component: () => import('@/views/AdminView.vue'),
      meta: { requiresAuth: true, requiresOnboarding: true, requiresAdmin: true }
    },
    {
      path: '/:pathMatch(.*)*',
      component: () => import('@/views/NotFoundView.vue'),
      meta: { requiresAuth: false }
    }
  ]
})

router.beforeEach(async (to) => {
  const authStore = useAuthStore()
  await authStore.init()

  if (to.meta.requiresAuth && !authStore.isLoggedIn) {
    return { path: '/', query: { redirect: to.fullPath } }
  }

  if (to.path === '/' && authStore.isLoggedIn) {
    return safeRedirect(to.query.redirect) ?? '/home'
  }

  if (to.meta.requiresOnboarding && !authStore.isOnboarded) {
    return '/onboarding'
  }

  if (authStore.isLoggedIn && authStore.isOnboarded && to.path === '/onboarding') {
    return '/home'
  }

  if (to.meta.requiresAdmin && !authStore.isAdmin) {
    return '/home'
  }

  if (to.meta.requiresCoordinator && !authStore.canActAsCoordinator) {
    return '/home'
  }

  if (to.path === '/home' && authStore.isLoggedIn && authStore.isOnboarded) {
    if (authStore.canActAsCoordinator) {
      return '/coordinator'
    }
  }
})

export default router

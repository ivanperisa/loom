<script setup lang="ts">
import { ref } from 'vue'
import { useRoute } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { authService } from '@/services/auth.service'
import ThemeToggleButton from '@/components/common/ThemeToggleButton.vue'
import LocaleSwitcher from '@/components/common/LocaleSwitcher.vue'
import DevLoginPanel from '@/components/dev/DevLoginPanel.vue'
import GoogleSignInButton from '@/components/landing/GoogleSignInButton.vue'
import AccessCodeForm from '@/components/landing/AccessCodeForm.vue'
import LandingNetwork from '@/components/landing/LandingNetwork.vue'
import { safeRedirect } from '@/utils/redirect'

const devLogin = import.meta.env.VITE_DEV_LOGIN === 'true'

const route = useRoute()
const { t } = useI18n()

/** The API sends a failed or cancelled Google sign-in back here. */
const loginFailed = route.query.loginFailed !== undefined

const showAccessForm = ref(false)

/** Back to the page that asked for a sign-in, if there was one. */
function login() {
  authService.login(safeRedirect(route.query.redirect) ?? '/home')
}
</script>

<template>
  <main class="relative min-h-screen bg-dark text-light">
    <!-- Phones: app-style screen, the Loom name over the network, sign-in within thumb reach. -->
    <div class="landing-phone relative flex min-h-dvh flex-col sm:hidden">
      <LandingNetwork cover class="landing-phone-network opacity-60" />

      <header class="relative z-10 flex h-14 items-center justify-end gap-3 px-5">
        <ThemeToggleButton />
        <LocaleSwitcher />
      </header>

      <section class="relative z-10 flex flex-1 flex-col justify-end px-6 pb-8 pt-10">
        <h1 class="text-7xl font-black leading-none tracking-tight text-light">{{ t('common.appName') }}</h1>
        <p class="mt-4 text-lg font-semibold leading-snug text-primary-text">{{ t('landing.tagline') }}</p>
        <p class="mt-3 text-[15px] leading-6 text-light/70">{{ t('landing.description') }}</p>
      </section>

      <section class="landing-phone-actions relative z-10 space-y-4 px-6">
        <p v-if="loginFailed" role="alert" class="rounded-lg border border-danger/30 bg-danger-fill px-3 py-2 text-sm text-danger-text">
          {{ t('common.signInFailed') }}
        </p>
        <GoogleSignInButton class="w-full py-3.5" @click="login" />
        <AccessCodeForm v-if="showAccessForm" @cancel="showAccessForm = false" />
        <button
          v-else
          type="button"
          class="block w-full py-1 text-center text-sm font-medium text-light/50 transition active:text-light/80"
          @click="showAccessForm = true"
        >
          {{ t('landing.accessTab') }}
        </button>
        <DevLoginPanel v-if="devLogin" />
      </section>
    </div>

    <!-- Larger screens: sign-in card beside the network. -->
    <div class="relative min-h-screen overflow-hidden max-sm:hidden">
      <div class="absolute right-6 top-0 z-20 flex h-16 items-center gap-3">
        <ThemeToggleButton />
        <LocaleSwitcher />
      </div>

      <div class="relative z-10 flex min-h-screen flex-col lg:flex-row">
        <section class="relative z-10 flex w-full flex-1 items-center px-6 py-12 lg:w-1/3 lg:flex-none lg:px-12">
          <article class="landing-card relative w-full max-w-xl bg-dark p-8 pb-12 lg:translate-x-[80px] lg:rounded-[0_30px_30px_0]">
            <p v-if="loginFailed" role="alert" class="mb-4 rounded-lg border border-danger/30 bg-danger-fill px-3 py-2 text-sm text-danger-text">
              {{ t('common.signInFailed') }}
            </p>
            <button
              v-if="!showAccessForm"
              type="button"
              class="absolute bottom-4 right-6 text-xs font-medium text-light/40 underline-offset-2 transition hover:text-light/70 hover:underline"
              @click="showAccessForm = true"
            >
              {{ t('landing.accessTab') }}
            </button>

            <h1 class="text-5xl font-black tracking-tight text-light">{{ t('common.appName') }}</h1>
            <p class="mt-4 text-lg font-semibold text-primary-text">{{ t('landing.tagline') }}</p>
            <p class="mt-5 max-w-md text-base leading-7 text-light">{{ t('landing.description') }}</p>

            <GoogleSignInButton class="mt-8" @click="login" />

            <AccessCodeForm v-if="showAccessForm" class="mt-6 border-t border-hairline pt-5" @cancel="showAccessForm = false" />

            <DevLoginPanel v-if="devLogin" />
          </article>
        </section>

        <section class="relative flex min-h-[45vh] w-full items-center justify-center overflow-hidden p-8 lg:min-h-0 lg:flex-1">
          <LandingNetwork class="opacity-70" />
          <!-- The left padding balances the letter-spacing trailing each line, which would push centred lines off-centre. -->
          <h2 class="relative z-10 max-w-3xl text-balance pl-[0.2em] text-center text-5xl font-black uppercase leading-tight tracking-[0.2em] text-light">
            {{ t('landing.visualTitle') }}
          </h2>
        </section>
      </div>
    </div>
  </main>
</template>

<style scoped>
.landing-card {
  border-radius: 1.5rem;
  border: 1px solid rgba(234, 88, 12, 0.2);
  box-shadow: 24px 0 45px rgba(0, 0, 0, 0.5);
  transition: box-shadow 0.25s ease, transform 0.25s ease;
}

[data-theme="light"] .landing-card {
  border-color: rgba(0, 0, 0, 0.15);
  box-shadow: 6px 6px 36px rgba(0, 0, 0, 0.18);
}

@media (hover: hover) {
  .landing-card:hover {
    transform: translateY(-2px);
    box-shadow:
      0 20px 60px rgba(0, 0, 0, 0.7),
      0 0 60px rgba(234, 88, 12, 0.15);
  }

  [data-theme="light"] .landing-card:hover {
    box-shadow:
      0 8px 32px rgba(0, 0, 0, 0.12),
      0 0 40px rgba(234, 88, 12, 0.08);
  }
}

/* The network fades out towards the text so the headline stays readable. */
.landing-phone-network {
  height: 62%;
  bottom: auto;
  mask-image: linear-gradient(to bottom, #000 35%, transparent);
}

.landing-phone-actions {
  padding-bottom: calc(1.5rem + env(safe-area-inset-bottom));
}
</style>

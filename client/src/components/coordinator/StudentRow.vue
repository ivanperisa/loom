<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { statusColorClass } from '@/utils/statusColors'
import type { CoordinatorStudentResponse } from '@/types/coordinator.types'
import { EllipsisVerticalIcon, ExternalLinkIcon, LinkIcon } from '@lucide/vue'
import UserAvatar from '@/components/common/UserAvatar.vue'
import { userRole } from '@/utils/userRole'

/** One student in the coordinator's list, showing their newest exchange (the others are behind "+n"). */
const props = defineProps<{ student: CoordinatorStudentResponse; actionsOpen: boolean }>()
const emit = defineEmits<{
  openExchanges: [event: MouseEvent]
  openActions: [event: MouseEvent]
  openSheet: []
  createExchange: []
  copyLink: [exchangeGuid: string]
  navigate: []
}>()

const { t } = useI18n()
const primary = computed(() => props.student.exchanges[0])
const extraCount = computed(() => Math.max(props.student.exchanges.length - 1, 0))
</script>

<template>
  <div class="group relative" data-menu-anchor>
    <!-- Stretched link: click anywhere on the row to open its primary exchange -->
    <RouterLink
      v-if="primary"
      :to="`/exchange/${primary!.guid}`"
      class="absolute inset-0 z-0 rounded-2xl md:rounded-none focus-visible:outline focus-visible:outline-2 focus-visible:outline-primary focus-visible:-outline-offset-2"
      :aria-label="`${student.name} — ${primary!.partnerInstitutionName}`"
      @click="emit('navigate')"
    />
    <button
      v-else
      type="button"
      class="absolute inset-0 z-0 text-left focus-visible:outline focus-visible:outline-2 focus-visible:outline-primary focus-visible:-outline-offset-2"
      :aria-label="`${t('coordinator.createExchange')} — ${student.name}`" :title="`${t('coordinator.createExchange')} — ${student.name}`"
      @click="emit('createExchange')"
    />

    <div class="relative pointer-events-none rounded-2xl border border-hairline bg-dark-2 p-4 pt-3.5 transition group-active:bg-dark md:hidden">
      <div class="flex items-center gap-3">
        <UserAvatar :name="student.name" :role="userRole.Student" />
      <div class="min-w-0 flex-1">
        <p class="truncate font-semibold text-light">{{ student.name }}</p>
        <p class="mt-0.5 flex flex-wrap items-center gap-x-2 text-xs">
          <span v-if="student.jmbag" class="font-mono text-light/50">{{ student.jmbag }}</span>
          <span v-if="student.isPlaceholder" class="flex items-center gap-1 font-medium text-warning-text">
            <span class="h-1.5 w-1.5 rounded-full bg-warning" aria-hidden="true"></span>{{ t('coordinator.placeholder') }}
          </span>
        </p>
      </div>
      <button
        type="button"
        class="btn-icon pointer-events-auto -mr-2 h-10 w-10 shrink-0"
        :aria-label="`${t('coordinator.table.actions')} — ${student.name}`"
        @click.stop="emit('openSheet')"
      >
        <EllipsisVerticalIcon class="h-5 w-5" />
      </button>
      </div>
      <div v-if="primary" class="mt-3 rounded-xl bg-dark px-3 py-2.5">
          <div class="flex items-start justify-between gap-2">
            <p class="min-w-0 text-sm font-medium leading-snug text-light">{{ primary!.partnerInstitutionName }}</p>
            <span class="shrink-0 rounded-full border px-2 py-0.5 text-[11px] font-semibold" :class="statusColorClass[primary!.learningAgreementStatus]">
              {{ t(`documentStatus.${primary!.learningAgreementStatus}`) }}
            </span>
          </div>
          <p class="mt-1 flex items-center gap-2 text-xs text-light/50">
            <span>{{ primary!.academicYear }} · {{ t(`exchangeSemester.${primary!.semesterType}`) }}</span>
            <button
              v-if="extraCount > 0"
              type="button"
              class="pointer-events-auto -my-1 rounded-full bg-fill px-2 py-1 text-[11px] font-medium text-light/70 active:bg-primary active:text-white"
              @click.stop="emit('openExchanges', $event)"
            >
              {{ t('coordinator.table.moreExchanges', { n: extraCount }) }}
            </button>
          </p>
        </div>
      <p v-else class="mt-2 pl-11 text-sm text-light/40">{{ t('coordinator.noExchangeTap') }}</p>
    </div>

    <div class="coord-row-grid relative pointer-events-none gap-4 px-4 py-3 transition group-hover:bg-dark">
      <div class="coord-cell-student min-w-0">
        <p class="truncate text-sm font-semibold text-light" :title="student.name">{{ student.name }}</p>
        <p v-if="student.jmbag" class="mt-0.5 whitespace-nowrap font-mono text-xs text-light/50">{{ student.jmbag }}</p>
        <p
          v-if="student.isPlaceholder"
          class="mt-0.5 flex items-center gap-1.5 text-[11px] font-medium text-warning-text"
          :title="t('coordinator.placeholderHint')"
        >
          <span class="h-1.5 w-1.5 shrink-0 rounded-full bg-warning" aria-hidden="true"></span>
          {{ t('coordinator.placeholder') }}
        </p>
      </div>

      <div class="coord-cell-exchange min-w-0">
        <template v-if="primary">
          <div class="flex flex-wrap items-center gap-2">
            <span class="truncate text-sm text-light">{{ primary!.partnerInstitutionName }}</span>
            <button
              v-if="extraCount > 0"
              type="button"
              class="pointer-events-auto shrink-0 rounded-full bg-fill px-2 py-0.5 text-[11px] font-medium text-light/60 transition hover:bg-primary hover:text-white"
              @click.stop="emit('openExchanges', $event)"
            >
              {{ t('coordinator.table.moreExchanges', { n: extraCount }) }}
            </button>
          </div>
          <p class="mt-0.5 truncate text-xs text-light/40">
            {{ primary!.homeProgramName
            }}<span v-if="primary!.homeProfileName"> &middot; {{ primary!.homeProfileName }}</span>
          </p>
        </template>
        <span v-else class="text-sm text-light/30">{{ t('coordinator.table.none') }}</span>
      </div>

      <div class="coord-cell-period min-w-0 md:text-center">
        <template v-if="primary">
          <p class="truncate text-sm text-light/70">
            {{ primary!.academicYear }}<span class="text-xs text-light/40 md:hidden"> · {{ t(`exchangeSemester.${primary!.semesterType}`) }}</span>
          </p>
          <p class="hidden truncate text-xs text-light/40 md:block">{{ t(`exchangeSemester.${primary!.semesterType}`) }}</p>
        </template>
        <span v-else class="text-sm text-light/30">{{ t('coordinator.table.none') }}</span>
      </div>

      <div class="coord-cell-status flex md:justify-center">
        <span
          v-if="primary"
          class="rounded-full border px-2.5 py-0.5 text-xs font-semibold"
          :class="statusColorClass[primary!.learningAgreementStatus]"
        >
          {{ t(`documentStatus.${primary!.learningAgreementStatus}`) }}
        </span>
        <span v-else class="text-sm text-light/30">{{ t('coordinator.table.none') }}</span>
      </div>

      <div class="coord-cell-links flex items-center justify-self-center gap-0.5">
        <button
          v-if="student.isPlaceholder && primary"
          type="button"
          :title="t('exchangeAccess.copyLink')"
          class="btn-icon pointer-events-auto shrink-0"
          @click.stop="emit('copyLink', primary!.guid)"
        >
          <LinkIcon class="h-3.5 w-3.5" />
        </button>
        <span v-else class="h-7 w-7 shrink-0"></span>

        <a
          v-if="primary?.ewpLink"
          :href="primary!.ewpLink!"
          target="_blank"
          rel="noopener noreferrer"
          :title="t('exchange.ewpLink')"
          class="btn-icon pointer-events-auto shrink-0"
          @click.stop
        >
          <ExternalLinkIcon :size="12" />
        </a>
        <span v-else class="h-7 w-7 shrink-0"></span>
      </div>

      <button
        type="button"
        class="coord-cell-menu btn-icon pointer-events-auto justify-self-center"
        :aria-expanded="actionsOpen"
        aria-haspopup="true"
        :aria-label="`${t('coordinator.table.actions')} — ${student.name}`" :title="`${t('coordinator.table.actions')} — ${student.name}`"
        @click.stop="emit('openActions', $event)"
      >⋯</button>
    </div>
  </div>
</template>

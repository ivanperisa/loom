<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { institutionService } from '@/services/institution.service'
import CourseUrlLink from '@/components/common/CourseUrlLink.vue'
import type { PartnerCourseResponse, PartnerCourseUsage } from '@/types/institution.types'
import { nWord } from '@/utils/plural'
import { CheckIcon, EllipsisVerticalIcon, ExternalLinkIcon, RotateCcwIcon, SquarePenIcon, Trash2Icon, XIcon } from '@lucide/vue'
import ActionSheet, { type SheetAction } from '@/components/common/ActionSheet.vue'

const props = defineProps<{
  course: PartnerCourseResponse
  selectable: boolean
  selected: boolean
  busy: boolean
}>()
const emit = defineEmits<{
  'toggle-select': [courseId: number]
  edit: [course: PartnerCourseResponse]
  delete: [courseId: number]
  restore: [courseId: number]
}>()

const { t, locale } = useI18n()

const sheetOpen = ref(false)

function courseActions(): SheetAction[] {
  const c = props.course
  const actions: SheetAction[] = []
  if (c.url) actions.push({ label: t('admin.institutions.courseUrl'), icon: ExternalLinkIcon, run: () => window.open(c.url!, '_blank', 'noopener') })
  if (c.isDeleted) {
    actions.push({ label: t('admin.institutions.restore'), icon: RotateCcwIcon, disabled: props.busy, run: () => emit('restore', c.id) })
  } else {
    actions.push({ label: t('admin.institutions.editCourse'), icon: SquarePenIcon, run: () => emit('edit', c) })
    actions.push({ label: t('admin.institutions.deleteCourse'), icon: Trash2Icon, danger: true, disabled: props.busy, run: () => emit('delete', c.id) })
  }
  return actions
}

const expanded = ref(false)
const usage = ref<PartnerCourseUsage | null>(null)
const loadingUsage = ref(false)

async function toggleUsage() {
  if (expanded.value) {
    expanded.value = false
    return
  }
  expanded.value = true
  if (usage.value) return
  loadingUsage.value = true
  try {
    const res = await institutionService.getPartnerCourseUsage(props.course.id)
    usage.value = res.data
  } finally {
    loadingUsage.value = false
  }
}

function levelLabel(level: string) {
  const map: Record<string, string> = {
    Undergraduate: t('admin.institutions.levelUndergraduate'),
    Graduate: t('admin.institutions.levelGraduate'),
    Postgraduate: t('admin.institutions.levelPostgraduate'),
  }
  return map[level] ?? level
}

function semesterLabel(semester: string) {
  return t(`exchangeSemester.${semester}`)
}
</script>

<template>
  <div class="overflow-hidden rounded-2xl border border-hairline bg-dark-2 lg:rounded-none lg:border-0 lg:bg-transparent">
    <div
      class="admin-course-grid cursor-pointer gap-x-2 py-3.5 pl-4 pr-2 text-sm transition lg:gap-3 lg:px-4 lg:py-3"
      :class="[course.isDeleted ? 'opacity-60' : '', selectable ? 'has-checkbox hover:bg-primary/5' : 'hover:bg-dark']"
      @click="selectable ? emit('toggle-select', course.id) : toggleUsage()"
    >
      <span
        v-if="selectable"
        class="ac-check flex h-4 w-4 shrink-0 items-center justify-center rounded border transition-colors"
        :class="selected ? 'border-primary bg-primary' : 'border-hairline bg-fill-soft'"
      >
        <CheckIcon v-if="selected" class="h-3 w-3 text-white" />
      </span>

      <span class="ac-code min-w-0">
        <span :title="course.code" class="inline-block max-w-full truncate rounded border border-primary/30 bg-primary/10 px-1.5 py-0.5 align-middle font-mono text-xs text-primary-text">{{ course.code }}</span>
      </span>

      <p class="ac-name line-clamp-2 text-light max-lg:font-semibold" :title="course.name">{{ course.name }}</p>

      <p class="ac-name-hr line-clamp-2 text-light/70 max-lg:text-[13px] max-lg:text-light/50" :class="{ 'max-lg:hidden': !course.nameHr }" :title="course.nameHr || undefined">{{ course.nameHr || '—' }}</p>
      <span class="ac-sem truncate text-light/70 max-lg:mt-1.5 max-lg:justify-self-start max-lg:rounded-md max-lg:bg-fill-soft max-lg:px-2 max-lg:py-0.5 max-lg:text-xs">{{ semesterLabel(course.semester) }}</span>
      <span class="ac-level truncate text-light/70 max-lg:mt-1.5 max-lg:justify-self-start max-lg:rounded-md max-lg:bg-fill-soft max-lg:px-2 max-lg:py-0.5 max-lg:text-xs">{{ levelLabel(course.level) }}</span>
      <span class="ac-ects text-light/70 max-lg:mt-1.5 max-lg:justify-self-start max-lg:rounded-md max-lg:bg-fill-soft max-lg:px-2 max-lg:py-0.5 max-lg:text-xs">{{ course.ects }}<span class="lg:hidden"> ECTS</span></span>

      <button type="button" class="ac-actions btn-icon h-10 w-10 justify-self-end lg:hidden" :aria-label="t('common.moreActions')" @click.stop="sheetOpen = true">
        <EllipsisVerticalIcon class="h-5 w-5" />
      </button>
      <div class="ac-actions hidden items-center justify-end gap-1 lg:flex" @click.stop>
        <CourseUrlLink
          v-if="course.url"
          block
          :size="12"
          :url="course.url"
          :title="t('admin.institutions.courseUrl')"
          class="flex h-6 w-6 items-center justify-center rounded transition hover:bg-primary/10"
        />
        <button
          v-if="course.isDeleted"
          type="button"
          class="btn btn-success btn-sm"
          :disabled="busy"
          @click="emit('restore', course.id)"
        >
          {{ t('admin.institutions.restore') }}
        </button>
        <template v-else>
          <button
            type="button"
            class="btn-icon"
            :title="t('admin.institutions.editCourse')"
            @click="emit('edit', course)"
          >
            <SquarePenIcon class="h-3 w-3" />
          </button>
          <button
            type="button"
            class="btn-icon btn-icon-danger"
            :disabled="busy"
            :title="t('admin.institutions.deleteCourse')"
            @click="emit('delete', course.id)"
          >
            <XIcon class="h-3 w-3" />
          </button>
        </template>
      </div>
    </div>

    <ActionSheet v-if="sheetOpen" :title="course.name" :subtitle="course.code" :actions="courseActions()" @close="sheetOpen = false" />

    <!-- Course usage detail -->
    <div v-if="expanded" class="border-t border-hairline-soft px-4 py-2.5 pl-11 text-xs">
      <div v-if="loadingUsage" class="h-4 w-32 animate-pulse rounded bg-fill-soft"></div>
      <template v-else-if="usage">
        <p v-if="usage.exchangeCount === 0" class="text-light/30">
          {{ t('admin.institutions.usage.empty') }}
        </p>
        <template v-else>
          <p class="mb-1.5 font-medium text-light/50">
            {{ t('admin.institutions.usage.usedIn') }}
            {{ nWord(usage.exchangeCount, locale, { en: ['exchange', 'exchanges'], hr: ['razmjeni', 'razmjene', 'razmjena'] }) }}
          </p>
          <div class="space-y-1">
            <div
              v-for="(group, gi) in usage.groups"
              :key="gi"
              class="flex flex-wrap items-center justify-between gap-2 rounded bg-fill-soft px-2 py-1"
            >
              <div class="min-w-0 text-light/70">
                <span>{{ group.programName }} &middot; {{ group.profileName }}</span>
                <span class="mx-1 text-light/30">&rarr;</span>
                <span class="text-light">
                  <template v-if="group.recognizedAsIsvuCode">[{{ group.recognizedAsIsvuCode }}] </template>{{ group.recognizedAsName }}
                </span>
              </div>
              <div class="flex shrink-0 flex-wrap items-center gap-1.5">
                <span class="rounded bg-fill px-1.5 py-0.5 text-light/50">{{ group.exchangeCount }}&times;</span>
                <span v-for="year in group.academicYears" :key="year" class="rounded bg-primary/10 px-1.5 py-0.5 text-primary-text">{{ year }}</span>
                <span class="font-medium text-light/60">{{ group.totalAwardedEcts }} ECTS</span>
              </div>
            </div>
          </div>
        </template>
      </template>
    </div>
  </div>
</template>


<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import SearchInput from '@/components/common/SearchInput.vue'
import SearchableSelect from '@/components/common/SearchableSelect.vue'
import ShowDeletedToggle from '@/components/common/ShowDeletedToggle.vue'
import { MergeIcon } from '@lucide/vue'
import FilterDisclosure from '@/components/common/FilterDisclosure.vue'

defineProps<{
  search: string
  semester: string | null
  level: string | null
  showDeleted: boolean
  hasDeleted: boolean
  mergeSelecting: boolean
  canMerge: boolean
  selectedCount: number
}>()
const emit = defineEmits<{
  'update:search': [value: string]
  'update:semester': [value: string | null]
  'update:level': [value: string | null]
  'update:showDeleted': [value: boolean]
  'start-merge': []
  'confirm-merge': []
  'cancel-merge': []
}>()

const { t } = useI18n()

const semesterOptions = computed(() => [
  { value: null, label: t('admin.institutions.allSemesters') },
  { value: 'Winter', label: t('exchangeSemester.Winter') },
  { value: 'Summer', label: t('exchangeSemester.Summer') },
  { value: 'Both', label: t('exchangeSemester.Both') },
])

const levelOptions = computed(() => [
  { value: null, label: t('admin.institutions.allLevels') },
  { value: 'Undergraduate', label: t('admin.institutions.levelUndergraduate') },
  { value: 'Graduate', label: t('admin.institutions.levelGraduate') },
  { value: 'Postgraduate', label: t('admin.institutions.levelPostgraduate') },
])
</script>

<template>
  <div class="mb-2 flex flex-wrap items-center justify-between gap-3">
    <div class="flex flex-1 flex-wrap items-center gap-2">
      <SearchInput
        :model-value="search"
        :placeholder="t('admin.institutions.searchCourses')"
        class="min-w-0 flex-1 sm:min-w-[160px]"
        @update:model-value="emit('update:search', $event)"
      />
      <FilterDisclosure :active-count="[semester, level].filter((v) => v !== null).length + (showDeleted ? 1 : 0)">
      <SearchableSelect
        :model-value="semester"
        :options="semesterOptions"
        :placeholder="t('admin.institutions.allSemesters')"
        :searchable="false"
        class="w-full sm:w-auto sm:min-w-[130px] sm:max-w-[180px]"
        @update:model-value="emit('update:semester', $event)"
      />
      <SearchableSelect
        :model-value="level"
        :options="levelOptions"
        :placeholder="t('admin.institutions.allLevels')"
        :searchable="false"
        class="w-full sm:w-auto sm:min-w-[140px] sm:max-w-[190px]"
        @update:model-value="emit('update:level', $event)"
      />
      <div v-if="hasDeleted || (!mergeSelecting && canMerge)" class="grid grid-cols-2 gap-2 sm:ml-auto sm:flex sm:items-center">
        <ShowDeletedToggle v-if="hasDeleted" :model-value="showDeleted" @update:model-value="emit('update:showDeleted', $event)" />
        <button
          v-if="!mergeSelecting && canMerge"
          type="button"
          class="btn btn-secondary shrink-0"
          :class="{ 'col-span-2': !hasDeleted }"
          @click="emit('start-merge')"
        >
          <MergeIcon class="h-4 w-4" />
          {{ t('admin.institutions.mergeCourses') }}
        </button>
      </div>
      </FilterDisclosure>
    </div>

    <div v-if="mergeSelecting" class="flex w-full shrink-0 items-center gap-2 sm:w-auto">
      <template v-if="mergeSelecting">
        <button
          type="button"
          class="btn btn-primary shrink-0 max-sm:flex-1"
          :disabled="selectedCount < 2"
          @click="emit('confirm-merge')"
        >
          {{ t('admin.institutions.mergeSelected', { count: selectedCount }) }}
        </button>
        <button
          type="button"
          class="btn btn-secondary shrink-0"
          @click="emit('cancel-merge')"
        >
          {{ t('admin.institutions.cancel') }}
        </button>
      </template>
    </div>
  </div>
</template>

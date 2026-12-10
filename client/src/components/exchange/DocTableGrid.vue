<script setup lang="ts">
import { useI18n } from 'vue-i18n'

withDefaults(
  defineProps<{
    totalCols?: number
    minWidth?: number
    firstColWidth?: number
  }>(),
  {
    totalCols: 30,
    minWidth: 900,
    firstColWidth: 50,
  },
)

const { t, locale } = useI18n()
</script>

<template>
  <div class="doc-table-wrap">
    <div class="scroll-x-hint rounded-sm" tabindex="0" :aria-label="t('table.semester')">
      <table :lang="locale" :style="{ borderCollapse: 'separate', borderSpacing: 0, width: '100%', minWidth: `${minWidth}px`, tableLayout: 'fixed' }">
        <colgroup>
          <col :style="{ width: `${firstColWidth}px` }" />
          <col v-for="c in totalCols" :key="c" />
        </colgroup>
        <thead>
          <tr>
            <th class="doc-head doc-sticky">{{ t('table.semester') }}</th>
            <th v-for="col in totalCols" :key="col" class="doc-head doc-head--num">{{ col }}</th>
          </tr>
        </thead>
        <tbody>
          <slot />
        </tbody>
      </table>
    </div>

    <div class="doc-legend">
      <slot name="legend" />
    </div>
  </div>
</template>

<style scoped>
.doc-table-wrap {
  font-family: Calibri, Arial, sans-serif;
}

.doc-legend {
  margin-top: 8px;
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  align-items: center;
}

.doc-head {
  border: 1px solid var(--doc-border);
  background: var(--doc-head-bg);
  font-size: 10px;
  padding: 4px;
  text-align: center;
  color: var(--doc-text);
}

.doc-head--num {
  font-weight: normal;
  padding: 4px 0;
}

.doc-sticky,
:deep(tbody > tr > th:first-child) {
  position: sticky;
  left: 0;
  z-index: 2;
  box-shadow: 6px 0 8px -4px rgba(0, 0, 0, 0.45);
}

/* Separate borders (each cell owns its right and bottom edge) so the sticky column keeps its borders while the
   rest scrolls under it; collapsed borders stay behind and let the slots show through. */
table :deep(th),
table :deep(td) {
  border-width: 0 1px 1px 0 !important;
}
thead th {
  border-top-width: 1px !important;
}
.doc-sticky,
:deep(tbody > tr > th:first-child) {
  border-left-width: 1px !important;
}
</style>

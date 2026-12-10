<script setup lang="ts">
/** Decorative animated network behind the landing headline. `cover` fills the area instead of fitting inside it. */
defineProps<{ cover?: boolean }>()
</script>

<template>
  <div class="pointer-events-none absolute inset-0 overflow-hidden" aria-hidden="true">
    <svg
      viewBox="40 0 1000 700"
      :preserveAspectRatio="cover ? 'xMidYMid slice' : 'xMidYMid meet'"
      class="network-svg absolute inset-0 h-full w-full"
    >
      <g fill="none" stroke="#FB923C" stroke-width="2">
        <path d="M110 140 L320 200 L520 120 L760 220 L900 150" />
        <path d="M150 360 L350 300 L520 420 L730 340 L880 450" />
        <path d="M110 540 L310 470 L540 560 L760 500 L900 580" />
        <path d="M320 200 L350 300 L310 470" />
        <path d="M520 120 L520 420 L540 560" />
        <path d="M760 220 L730 340 L760 500" />
      </g>
      <g fill="var(--color-light)">
        <circle cx="110" cy="140" r="6" />
        <circle cx="320" cy="200" r="6" />
        <circle cx="520" cy="120" r="6" />
        <circle cx="760" cy="220" r="6" />
        <circle cx="900" cy="150" r="6" />
        <circle cx="150" cy="360" r="6" />
        <circle cx="350" cy="300" r="6" />
        <circle cx="520" cy="420" r="6" />
        <circle cx="730" cy="340" r="6" />
        <circle cx="880" cy="450" r="6" />
        <circle cx="110" cy="540" r="6" />
        <circle cx="310" cy="470" r="6" />
        <circle cx="540" cy="560" r="6" />
        <circle cx="760" cy="500" r="6" />
        <circle cx="900" cy="580" r="6" />
      </g>
    </svg>

    <div class="floating floating-a"></div>
    <div class="floating floating-b"></div>
    <div class="floating floating-c"></div>
    <div class="floating floating-d"></div>
  </div>
</template>

<style scoped>
.floating {
  position: absolute;
  border-radius: 9999px;
  filter: blur(0.3px);
  animation: float 10s ease-in-out infinite;
}
.floating-a { width: 180px; height: 180px; top: 10%; left: 12%; background: rgba(234, 88, 12, 0.15); }
.floating-b { width: 110px; height: 110px; top: 60%; left: 25%; background: rgba(251, 146, 60, 0.12); animation-delay: 1.3s; }
.floating-c { width: 150px; height: 150px; top: 18%; right: 16%; background: rgba(234, 88, 12, 0.08); animation-delay: 2.1s; }
.floating-d { width: 220px; height: 220px; top: 62%; right: 8%; background: rgba(251, 146, 60, 0.1); animation-delay: 0.8s; }

.network-svg path {
  stroke-dasharray: 18 12;
  animation: dash 16s linear infinite;
}

@keyframes float {
  0%, 100% { transform: translateY(0) scale(1); opacity: 0.55; }
  50% { transform: translateY(-18px) scale(1.04); opacity: 0.9; }
}
@keyframes dash {
  from { stroke-dashoffset: 420; }
  to { stroke-dashoffset: 0; }
}
@media (prefers-reduced-motion: reduce) {
  .floating, .network-svg path { animation: none; }
}
</style>

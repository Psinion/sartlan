<template>
  <section class="menu-layout">
    <header>
    </header>

    <main>
      <section class="menu">
        <slot name="menu" />
      </section>

      <section class="content">
        <slot />
      </section>
    </main>
  </section>
</template>

<script setup lang="ts">
</script>

<style scoped src="./MenuLayout.scss" />

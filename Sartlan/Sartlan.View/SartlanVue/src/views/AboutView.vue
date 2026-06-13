<template>
  <div class="about">
    <h1>This is an about page</h1>

    <button @click="sendToBackend"></button>
    {{kekes}}
  </div>
</template>

<style>
@media (min-width: 1024px) {
  .about {
    min-height: 100vh;
    display: flex;
    align-items: center;
  }
}
</style>

<script setup lang="ts">
import { ref } from 'vue'

const kekes = ref('')

const sendToBackend = () => {
  fetch('http://localhost:5000/api/projects/list', {
    method: 'GET',
  }).then(r => r.json());
}
</script>
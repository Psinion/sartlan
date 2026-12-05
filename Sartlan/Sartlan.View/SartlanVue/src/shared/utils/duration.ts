// Длительность перевода: секунды с десятыми до минуты, дальше минуты и целые секунды.
export function formatDuration(ms: number | null | undefined): string {
  if (!ms || ms <= 0) {
    return "—";
  }

  const totalSeconds = Math.round(ms / 1000);

  if (totalSeconds < 60) {
    return `${(ms / 1000).toFixed(1).replace(".", ",")} с`;
  }

  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;

  return `${minutes} мин ${seconds} с`;
}

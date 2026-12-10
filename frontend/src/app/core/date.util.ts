// Devuelve la fecha local del navegador en formato YYYY-MM-DD.
// Evita el desfase de toISOString(), que usa UTC y en Perú (UTC-5) cambia de día a las 19:00.
export function todayLocal(): string {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

// Static store header shown on every printed ticket. Edit these values directly
// if the address, phone, or store name changes — no other file needs to change.
export const STORE_INFO = {
  name: 'NEGOCIOS JACK',
  subtitle: 'CONTROL INTERNO DE VENTA',
  address: 'Av. Principal 123 - Sullana',
  phone: 'Tel: +51 987 654 321',
  caja: '01', // till/register number — hardcoded for now since there's a single POS station
  // Digits only, with country code, no spaces or symbols — used for the wa.me
  // link on the public catalog page. CHANGE THIS to the store's real WhatsApp number.
  whatsappNumber: '51987654321'
};

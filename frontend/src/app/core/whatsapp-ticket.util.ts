import { SaleReceipt } from '../models/sale.model';
import { STORE_INFO } from './store-info';

// Construye un enlace wa.me con el resumen del ticket formateado en texto plano
// para compartirlo con el cliente desde el POS o desde el historial de ventas.
export function buildTicketWhatsappUrl(receipt: SaleReceipt): string {
  const ticketNumber = `NV${STORE_INFO.caja}-${receipt.movementId.toString().padStart(6, '0')}`;
  const fecha = new Date(receipt.date).toLocaleString('es-PE', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });

  const lines: string[] = [
    `*${STORE_INFO.name}*`,
    `Nota de Venta: ${ticketNumber}`,
    `Fecha: ${fecha}`
  ];

  if (receipt.isVoided) {
    lines.push(`*⚠️ VENTA ANULADA*${receipt.voidReason ? ` (${receipt.voidReason})` : ''}`);
  }

  lines.push('');
  for (const item of receipt.items) {
    lines.push(`• ${item.quantity}x ${item.productName} — S/ ${item.subtotal.toFixed(2)}`);
  }

  lines.push('');
  lines.push(`*TOTAL: S/ ${receipt.total.toFixed(2)}*`);

  if (receipt.payments?.length) {
    const paymentText = receipt.payments
      .map(p => `${p.method} S/ ${p.amount.toFixed(2)}`)
      .join(', ');
    lines.push(`Pago: ${paymentText}`);
  }

  if (receipt.change > 0) {
    lines.push(`Vuelto: S/ ${receipt.change.toFixed(2)}`);
  }

  lines.push('');
  lines.push('¡Gracias por su preferencia!');

  return `https://wa.me/?text=${encodeURIComponent(lines.join('\n'))}`;
}

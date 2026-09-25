using InventoryDB.Data;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryDB.Controllers
{
    // "Fiado" module: customers who buy on credit, and their running balance owed.
    // Admin and Operator can both use this day-to-day (register a sale on credit,
    // take a payment) — nothing here is Admin-only, unlike Products.
    [ApiController]
    [Route("api/customers")]
    [Authorize(Roles = "Admin,Operator")]
    public class CustomersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CustomersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET /api/customers?search=&includeInactive=false
        [HttpGet]
        public async Task<ActionResult<List<CustomerDto>>> GetCustomers(
            [FromQuery] string? search = null,
            [FromQuery] bool includeInactive = false)
        {
            var query = _context.Customers.AsNoTracking().AsQueryable();

            if (!includeInactive)
                query = query.Where(c => c.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(c => c.FullName.ToLower().Contains(term));
            }

            var items = await query
                .OrderBy(c => c.FullName)
                .Select(c => ToDto(c))
                .ToListAsync();

            return Ok(items);
        }

        // POST /api/customers
        [HttpPost]
        public async Task<ActionResult<CustomerDto>> CreateCustomer([FromBody] CustomerCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var customer = new Customer
            {
                FullName = dto.FullName,
                Phone = dto.Phone
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return Ok(ToDto(customer));
        }

        // GET /api/customers/{id}/transactions
        // Full ledger: every fiado charge and every payment (abono), most recent first.
        [HttpGet("{id}/transactions")]
        public async Task<ActionResult<List<CustomerTransactionDto>>> GetTransactions(int id)
        {
            var exists = await _context.Customers.AnyAsync(c => c.Id == id);
            if (!exists) return NotFound(new { message = "Cliente no encontrado." });

            var transactions = await _context.CustomerTransactions.AsNoTracking()
                .Where(t => t.CustomerId == id)
                .OrderByDescending(t => t.Date)
                .Select(t => new CustomerTransactionDto
                {
                    Id = t.Id,
                    Type = t.Type.ToString(),
                    Amount = t.Amount,
                    Date = t.Date,
                    MovementId = t.MovementId,
                    Note = t.Note
                })
                .ToListAsync();

            return Ok(transactions);
        }

        // POST /api/customers/{id}/payments
        // Registers an abono (payment toward the debt) and reduces the balance.
        [HttpPost("{id}/payments")]
        public async Task<ActionResult<CustomerDto>> RegisterPayment(int id, [FromBody] CustomerPaymentCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound(new { message = "Cliente no encontrado." });

            if (dto.Amount > customer.Balance)
            {
                return BadRequest(new
                {
                    message = $"El pago (S/ {dto.Amount:F2}) es mayor a la deuda actual (S/ {customer.Balance:F2})."
                });
            }

            customer.Balance -= dto.Amount;

            _context.CustomerTransactions.Add(new CustomerTransaction
            {
                CustomerId = customer.Id,
                Type = CustomerTransactionType.Payment,
                Amount = dto.Amount,
                Note = dto.Note
            });

            await _context.SaveChangesAsync();

            return Ok(ToDto(customer));
        }

        // DELETE /api/customers/{id} — soft delete, keeps the ledger intact.
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeactivateCustomer(int id)
        {
            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound(new { message = "Cliente no encontrado." });

            customer.IsActive = false;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Cliente desactivado correctamente." });
        }

        private static CustomerDto ToDto(Customer c) => new()
        {
            Id = c.Id,
            FullName = c.FullName,
            Phone = c.Phone,
            Balance = c.Balance,
            IsActive = c.IsActive
        };
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Wallet.API.Data;

namespace Wallet.API.Controllers
{
    [ApiController]
    [Route("api/transactions")]
    public class TransactionController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TransactionController(AppDbContext context)
        {
            _context = context;
        }

        // 🔐 GET TRANSACTIONS WITH FILTER + PAGINATION
        [Authorize]
        [HttpGet]
        public IActionResult Get(
            int page = 1,
            int size = 10,
            decimal? min = null,
            decimal? max = null,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            try
            {
                // 🔒 Get logged-in user
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

                if (userIdClaim == null)
                    return Unauthorized("Invalid token");

                var userId = int.Parse(userIdClaim.Value);

                // 🔍 Base query (ONLY USER DATA)
                var query = _context.Transactions
                    .Where(x => x.UserId == userId)
                    .AsQueryable();

                // 🔥 FILTERS

                if (min.HasValue)
                    query = query.Where(x => x.Amount >= min.Value);

                if (max.HasValue)
                    query = query.Where(x => x.Amount <= max.Value);

                if (fromDate.HasValue)
                    query = query.Where(x => x.CreatedAt >= fromDate.Value);

                if (toDate.HasValue)
                    query = query.Where(x => x.CreatedAt <= toDate.Value);

                // 📊 TOTAL COUNT (for frontend pagination)
                var total = query.Count();

                // 📄 PAGINATION
                var data = query
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip((page - 1) * size)
                    .Take(size)
                    .ToList();

                return Ok(new
                {
                    page,
                    size,
                    total,
                    data
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Failed to fetch transactions",
                    error = ex.Message
                });
            }
        }
    }
}
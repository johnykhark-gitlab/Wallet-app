using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Wallet.API.Data;
using Wallet.API.DTOs;
using Wallet.API.Models;

namespace Wallet.API.Controllers
{
    [ApiController]
    [Route("api/wallet")]
    public class WalletController : ControllerBase
    {
        private readonly AppDbContext _context;

        public WalletController(AppDbContext context)
        {
            _context = context;
        }

        // 🛠 ADMIN: Add Money
        [Authorize(Roles = "Admin")]
        [HttpPost("add-money")]
        public async Task<IActionResult> AddMoney([FromBody] AddMoneyDto dto)
        {
            using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                if (dto.Amount <= 0)
                    return BadRequest(new { message = "Amount must be greater than zero" });

                var wallet = await _context.Wallets
                    .FirstOrDefaultAsync(x => x.UserId == dto.UserId);

                if (wallet == null)
                    return NotFound(new { message = "Wallet not found" });

                wallet.Balance += dto.Amount;

                await _context.Transactions.AddAsync(new Transaction
                {
                    UserId = dto.UserId,
                    Amount = dto.Amount,
                    Type = "Credit",
                    Status = "Success",
                    CreatedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                return Ok(new { message = "Money added successfully" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();

                return StatusCode(500, new
                {
                    message = "Failed to add money",
                    error = ex.Message
                });
            }
        }

        // 💰 USER: Recharge
        [Authorize(Roles = "User,Admin")]
        [HttpPost("recharge")]
        public async Task<IActionResult> Recharge([FromBody] RechargeDto dto)
        {
            using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                if (dto.Amount <= 0)
                    return BadRequest(new { message = "Invalid amount" });

                if (string.IsNullOrWhiteSpace(dto.RechargeType))
                    return BadRequest(new { message = "Recharge type required" });

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

                if (userIdClaim == null)
                    return Unauthorized();

                var userId = int.Parse(userIdClaim.Value);

                var wallet = await _context.Wallets
                    .FirstOrDefaultAsync(x => x.UserId == userId);

                if (wallet == null)
                    return NotFound(new { message = "Wallet not found" });

                if (wallet.Balance < dto.Amount)
                {
                    await tx.RollbackAsync();
                    return BadRequest(new { message = "Insufficient balance" });
                }

                wallet.Balance -= dto.Amount;

                await _context.Transactions.AddAsync(new Transaction
                {
                    UserId = userId,
                    Amount = dto.Amount,
                    Type = "Debit",
                    RechargeType = dto.RechargeType,
                    ReferenceId = Guid.NewGuid().ToString(),
                    Status = "Success",
                    CreatedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                return Ok(new { message = "Recharge successful" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();

                return StatusCode(500, new
                {
                    message = "Recharge failed",
                    error = ex.Message
                });
            }
        }

        [Authorize]
        [HttpGet("balance")]
        public IActionResult GetBalance()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);

            var wallet = _context.Wallets.FirstOrDefault(x => x.UserId == userId);

            if (wallet == null)
                return NotFound("Wallet not found");

            return Ok(new { balance = wallet.Balance });
        }
    }
}


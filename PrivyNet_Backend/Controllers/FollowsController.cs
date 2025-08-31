using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrivyNet_Backend.Data;
using PrivyNet_Backend.Models;
using System.Security.Claims;
using System.Threading.Tasks;

namespace PrivyNet_Backend.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class FollowsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public FollowsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("follow/{followeeId}")]
        public async Task<IActionResult> Follow(int followeeId)
        {
            var followerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            if (followerId == followeeId) return BadRequest("Cannot follow yourself.");

            if (await _context.Follows.AnyAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId))
                return BadRequest("Already following or requested.");

            var follow = new Follow
            {
                FollowerId = followerId,
                FolloweeId = followeeId
            };

            _context.Follows.Add(follow);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPut("accept/{followerId}")]
        public async Task<IActionResult> Accept(int followerId)
        {
            var followeeId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var follow = await _context.Follows
                .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId);

            if (follow == null) return NotFound();

            follow.IsAccepted = true;
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpDelete("unfollow/{followeeId}")]
        public async Task<IActionResult> Unfollow(int followeeId)
        {
            var followerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var follow = await _context.Follows
                .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId);

            if (follow == null) return NotFound();

            _context.Follows.Remove(follow);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("requests")]
        public async Task<IActionResult> GetFollowRequests()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var requests = await _context.Follows
                .Where(f => f.FolloweeId == userId && !f.IsAccepted)
                .Include(f => f.Follower)
                .Select(f => new { f.FollowerId, f.Follower.Username })
                .ToListAsync();
            return Ok(requests);
        }

        [HttpGet("accepted")]
        public async Task<IActionResult> GetAcceptedFollows()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var follows = await _context.Follows
                .Where(f => (f.FollowerId == userId || f.FolloweeId == userId) && f.IsAccepted)
                .Include(f => f.Follower)
                .Include(f => f.Followee)
                .Select(f => new
                {
                    Id = f.FollowerId == userId ? f.FolloweeId : f.FollowerId,
                    Username = f.FollowerId == userId ? f.Followee.Username : f.Follower.Username
                })
                .ToListAsync();
            return Ok(follows);
        }
    }
}
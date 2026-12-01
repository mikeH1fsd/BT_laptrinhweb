using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BlogApi.Data;
using BlogApi.Models;

namespace BlogApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PostsController : ControllerBase
    {
        private readonly BlogDbContext _context;

        public PostsController(BlogDbContext context)
        {
            _context = context;
        }

        private async Task<User?> GetCurrentUserAsync()
        {
            if (!Request.Headers.TryGetValue("X-User-Id", out var headerVal))
            {
                return null;
            }

            if (!int.TryParse(headerVal.FirstOrDefault(), out var userId))
            {
                return null;
            }

            return await _context.Users.FindAsync(userId);
        }

        private static bool CanModifyPost(User user, Post post)
        {
            if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return post.UserId.HasValue && post.UserId.Value == user.Id;
        }

        // GET: api/posts
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Post>>> GetPosts()
        {
            var posts = await _context.Posts
                .OrderByDescending(p => p.Id)
                .ToListAsync();
            return Ok(posts);
        }

        // GET: api/posts/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Post>> GetPost(int id)
        {
            var post = await _context.Posts.FindAsync(id);

            if (post == null)
            {
                return NotFound(new { message = $"Không tìm thấy bài viết với mã {id}" });
            }

            return Ok(post);
        }

        // POST: api/posts
        [HttpPost]
        public async Task<ActionResult<Post>> CreatePost([FromBody] Post post)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser == null)
            {
                return Unauthorized(new { message = "Vui lòng đăng nhập để đăng bài viết!" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            post.Id = 0;
            post.UserId = currentUser.Id;

            if (string.IsNullOrWhiteSpace(post.Date))
            {
                post.Date = DateTime.Now.ToString("dd/MM/yyyy");
            }

            if (string.IsNullOrWhiteSpace(post.Author))
            {
                post.Author = currentUser.Email;
            }

            if (string.IsNullOrWhiteSpace(post.Excerpt) && !string.IsNullOrWhiteSpace(post.Content))
            {
                post.Excerpt = post.Content.Length > 120 
                    ? post.Content.Substring(0, 120) + "..." 
                    : post.Content;
            }

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetPost), new { id = post.Id }, post);
        }

        // PUT: api/posts/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdatePost(int id, [FromBody] Post updatedPost)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser == null)
            {
                return Unauthorized(new { message = "Vui lòng đăng nhập để chỉnh sửa bài viết!" });
            }

            if (id != updatedPost.Id)
            {
                return BadRequest(new { message = "Mã bài viết không trùng khớp" });
            }

            var post = await _context.Posts.FindAsync(id);
            if (post == null)
            {
                return NotFound(new { message = $"Không tìm thấy bài viết với mã {id}" });
            }

            if (!CanModifyPost(currentUser, post))
            {
                return StatusCode(403, new { message = "Bạn không có quyền sửa bài viết của người khác!" });
            }

            post.Title = updatedPost.Title;
            post.Content = updatedPost.Content;
            post.Category = updatedPost.Category;

            if (!string.IsNullOrWhiteSpace(updatedPost.Excerpt))
            {
                post.Excerpt = updatedPost.Excerpt;
            }
            else if (!string.IsNullOrWhiteSpace(updatedPost.Content))
            {
                post.Excerpt = updatedPost.Content.Length > 120
                    ? updatedPost.Content.Substring(0, 120) + "..."
                    : updatedPost.Content;
            }

            if (!string.IsNullOrWhiteSpace(updatedPost.Author))
            {
                post.Author = updatedPost.Author;
            }
            if (!string.IsNullOrWhiteSpace(updatedPost.CoverImage))
            {
                post.CoverImage = updatedPost.CoverImage;
            }
            if (!string.IsNullOrWhiteSpace(updatedPost.ReadTime))
            {
                post.ReadTime = updatedPost.ReadTime;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PostExists(id))
                {
                    return NotFound();
                }
                throw;
            }

            return Ok(post);
        }

        // DELETE: api/posts/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePost(int id)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser == null)
            {
                return Unauthorized(new { message = "Vui lòng đăng nhập để xóa bài viết!" });
            }

            var post = await _context.Posts.FindAsync(id);
            if (post == null)
            {
                return NotFound(new { message = $"Không tìm thấy bài viết với mã {id}" });
            }

            if (!CanModifyPost(currentUser, post))
            {
                return StatusCode(403, new { message = "Bạn không có quyền xóa bài viết của người khác!" });
            }

            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Đã xóa thành công bài viết mã {id}" });
        }

        private bool PostExists(int id)
        {
            return _context.Posts.Any(e => e.Id == id);
        }
    }
}

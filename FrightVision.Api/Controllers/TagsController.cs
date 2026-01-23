using Microsoft.AspNetCore.Mvc;

namespace FrightVision.Api.Controllers
{
    [Route("api/Tags")]
    [ApiController]
    public class TagsController : ControllerBase
    {
        private readonly Data.DatabaseContext _db;

        public TagsController(Data.DatabaseContext db)  
        {
            _db = db;
        }

        [HttpPut]
        public async Task<ActionResult<IEnumerable<string>>> ValidateTags([FromBody] IEnumerable<string> epcs)
        {
            var tags = epcs.Where(e => _db.Tags.FirstOrDefault(t => t.EPC.StartsWith(e)) == null);

            if (tags?.Count() == 0)
            {
                return Ok();
            }
            else
            {
                return NotFound(tags);
            }
        }
    }
}

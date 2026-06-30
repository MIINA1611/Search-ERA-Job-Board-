using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.SkillDTOS;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    public class SkillController : ControllerBase
    {

        private readonly IUnitOfWork _unitOfWork;
        public SkillController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        [HttpGet("GetAllSkills")]
        public async Task<IActionResult> GetAllSkills()
        {
            var skills = await _unitOfWork.Skill.GetAll();
            if (skills == null)
                return NotFound();
            return Ok(skills);
        }
        [HttpPost("AddSkill")]
        [Authorize(Roles = Helper.EmployerRole + "," + Helper.AdminRole)]
        public async Task<IActionResult> AddSkill([FromBody] AddSkillDTO addSkillDTO)
        {
            if(!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var SearchSkill = await _unitOfWork.Skill.GetAll(x => x.SkillName == addSkillDTO.SkillName);

            if (SearchSkill.Count() > 0)
            {
                return BadRequest("Skill already exists");
            }

            var Skill = new JobBoard.Domain.Model.Skill
            {
                Id = Guid.NewGuid(),
                SkillName = addSkillDTO.SkillName
            };
            await _unitOfWork.Skill.AddAsync(Skill);
            await _unitOfWork.CompleteAsync();
            return Ok("Add Skill Successfully");
        }
        [HttpDelete("DeleteSkill/{Id:guid}")]
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> DeleteSkill(Guid Id)
        {
            var skill = await _unitOfWork.Skill.GetBy(x => x.Id == Id);
            if (skill == null)
            {
                return NotFound("Skill not found");
            }
            _unitOfWork.Skill.DeleteAlways(skill);
            await _unitOfWork.CompleteAsync();
            return Ok("Delete Skill Successfully");
        }
    }
}

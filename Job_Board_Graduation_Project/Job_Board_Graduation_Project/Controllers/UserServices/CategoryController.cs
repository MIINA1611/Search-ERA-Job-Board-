using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.CategoryDTOS;
using JobBoard.Infrastructure.DTO.JobDTOS;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public CategoryController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        [HttpGet("GetAllCategories")]
        public async Task<IActionResult> GetAllCategories()
        {
            var categories = await _unitOfWork.Category.GetAll();
            if (categories == null)
                return NotFound();

            var AllCategoryModel = categories.Select(c => new GetCategoryDTO
            {
                // افترضت إن الـ DTO فيه Id و CategoryName
                Id = c.Id,
                CategoryName = c.CategoryName
            }).ToList();


            return Ok(AllCategoryModel);

        }
        [HttpGet("GetCategoryById/{id}")]
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> GetCategoryById(Guid id)
        {
            var category = await _unitOfWork.Category.GetBy(m => m.Id == id);
            if (category == null)
            {
                return NotFound();
            }
            var categoryModel = new GetCategoryDTO
            {
                Id = category.Id,
                CategoryName = category.CategoryName
            };
            return Ok(categoryModel);


        }
        [HttpPost("AddCategory")]
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> AddCategory([FromBody] AddCategoryDTO Model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var categoryEntity = new Category()
            {
                Id = Guid.NewGuid(),
                CategoryName = Model.CategoryName
            };

            await _unitOfWork.Category.AddAsync(categoryEntity);
            await _unitOfWork.CompleteAsync();
            return Ok("Category Added Successfully");
        }
        [HttpPut("UpdateCategory/{Id}")]
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> UpdateCategory([FromBody] UpdateCategoryDTO Model, Guid Id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var categoryEntity = await _unitOfWork.Category.GetBy(m => m.Id == Id);

            if (categoryEntity == null)
            {
                return NotFound();
            }
            categoryEntity.CategoryName = Model.CategoryName;
            _unitOfWork.Category.Update(categoryEntity);
            await _unitOfWork.CompleteAsync();
            return Ok("Category Updated Successfully");
        }
        [HttpDelete("DeleteCategory/{Id}")]
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> DeleteCategory(Guid Id)
        {
            var categoryEntity = await _unitOfWork.Category.GetBy(m => m.Id == Id);
            if (categoryEntity == null)
            {
                return NotFound();
            }
            _unitOfWork.Category.DeleteAlways(categoryEntity);
            await _unitOfWork.CompleteAsync();
            return Ok("Category Deleted Successfully");
        }
    }
}

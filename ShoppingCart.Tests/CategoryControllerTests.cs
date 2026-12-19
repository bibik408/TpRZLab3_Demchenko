using Moq;
using ShoppingCart.DataAccess.Repositories;
using ShoppingCart.DataAccess.ViewModels;
using ShoppingCart.Models;
using ShoppingCart.Tests.Datasets;
using ShoppingCart.Web.Areas.Admin.Controllers;
using System.Linq.Expressions;
using Xunit;

namespace ShoppingCart.Tests
{
    public class CategoryControllerTests
    {
        private readonly Mock<ICategoryRepository> _categoryRepoMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly CategoryController _controller;

        public CategoryControllerTests()
        {
            _categoryRepoMock = new Mock<ICategoryRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _unitOfWorkMock.Setup(uow => uow.Category).Returns(_categoryRepoMock.Object);
            _controller = new CategoryController(_unitOfWorkMock.Object);
        }

        private void SetupGetTWithDataset()
        {
            _categoryRepoMock
                .Setup(r => r.GetT(It.IsAny<Expression<Func<Category, bool>>>(), It.IsAny<string?>()))
                .Returns((Expression<Func<Category, bool>> predicate, string? _) =>
                    CategoryDataset.Categories.FirstOrDefault(predicate.Compile())!);
        }

        [Fact]
        public void GetCategories_All_ReturnAllCategories()
        {
            // Arrange
            _categoryRepoMock.Setup(r => r.GetAll(It.IsAny<string?>()))
                .Returns(() => CategoryDataset.Categories);

            // Act
            var result = _controller.Get();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(CategoryDataset.Categories, result.Categories);
            _categoryRepoMock.Verify(r => r.GetAll(null), Times.Once);
        }

        [Fact]
        public void Get_EmptyRepository_ReturnsEmptyCategoriesList()
        {
            // Arrange
            _categoryRepoMock.Setup(r => r.GetAll(It.IsAny<string?>()))
                .Returns(Enumerable.Empty<Category>());

            // Act
            var result = _controller.Get();

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result.Categories);
            _categoryRepoMock.Verify(r => r.GetAll(null), Times.Once);
        }

        [Theory]
        [InlineData(1, "Test1")]
        [InlineData(2, "Test2")]
        [InlineData(4, "Test4")]
        public void GetById_ExistingId_ReturnsMatchingCategory(int id, string expectedName)
        {
            // Arrange
            SetupGetTWithDataset();

            // Act
            var result = _controller.Get(id);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.Category);
            Assert.Equal(id, result.Category.Id);
            Assert.Equal(expectedName, result.Category.Name);
            _categoryRepoMock.Verify(
                r => r.GetT(It.IsAny<Expression<Func<Category, bool>>>(), null),
                Times.Once);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(999)]
        public void GetById_NonExistentId_ReturnsNullCategory(int id)
        {
            // Arrange
            SetupGetTWithDataset();

            // Act
            var result = _controller.Get(id);

            // Assert
            Assert.NotNull(result);
            Assert.Null(result.Category);
            _categoryRepoMock.Verify(
                r => r.GetT(It.IsAny<Expression<Func<Category, bool>>>(), null),
                Times.Once);
        }

        [Fact]
        public void CreateUpdate_ValidNewCategory_CallsAddAndSave()
        {
            // Arrange
            var newCategory = new Category { Id = 0, Name = "Electronics", DisplayOrder = 5 };
            var vm = new CategoryVM { Category = newCategory };

            // Act
            _controller.CreateUpdate(vm);

            // Assert
            _categoryRepoMock.Verify(r => r.Add(newCategory), Times.Once);
            _categoryRepoMock.Verify(r => r.Update(It.IsAny<Category>()), Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void CreateUpdate_ValidExistingCategory_CallsUpdateAndSave()
        {
            // Arrange
            var existingCategory = new Category { Id = 2, Name = "UpdatedName", DisplayOrder = 10 };
            var vm = new CategoryVM { Category = existingCategory };

            // Act
            _controller.CreateUpdate(vm);

            // Assert
            _categoryRepoMock.Verify(r => r.Update(existingCategory), Times.Once);
            _categoryRepoMock.Verify(r => r.Add(It.IsAny<Category>()), Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void CreateUpdate_InvalidModelState_ThrowsExceptionAndDoesNotSave()
        {
            // Arrange
            _controller.ModelState.AddModelError("Name", "Category name is required");
            var vm = new CategoryVM { Category = new Category { Id = 0, Name = "" } };

            // Act
            var ex = Assert.Throws<Exception>(() => _controller.CreateUpdate(vm));

            // Assert
            Assert.Equal("Model is invalid", ex.Message);
            _categoryRepoMock.Verify(r => r.Add(It.IsAny<Category>()), Times.Never);
            _categoryRepoMock.Verify(r => r.Update(It.IsAny<Category>()), Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }

        [Fact]
        public void CreateUpdate_NullCategoryInViewModel_ThrowsNullReferenceException()
        {
            // Arrange
            var vm = new CategoryVM { Category = null! };

            // Act & Assert
            Assert.Throws<NullReferenceException>(() => _controller.CreateUpdate(vm));
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }

        [Fact]
        public void DeleteData_ExistingId_CallsDeleteAndSave()
        {
            // Arrange
            SetupGetTWithDataset();
            var expectedCategory = CategoryDataset.Categories.First(c => c.Id == 2);

            // Act
            _controller.DeleteData(2);

            // Assert
            _categoryRepoMock.Verify(r => r.Delete(expectedCategory), Times.Once);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void DeleteData_NonExistentId_ThrowsCategoryNotFoundException()
        {
            // Arrange
            SetupGetTWithDataset();

            // Act
            var ex = Assert.Throws<Exception>(() => _controller.DeleteData(999));

            // Assert
            Assert.Equal("Category not found", ex.Message);
            _categoryRepoMock.Verify(r => r.Delete(It.IsAny<Category>()), Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }

        [Fact]
        public void DeleteData_NullId_ThrowsCategoryNotFoundException()
        {
            // Arrange
            SetupGetTWithDataset();

            // Act
            var ex = Assert.Throws<Exception>(() => _controller.DeleteData(null));

            // Assert
            Assert.Equal("Category not found", ex.Message);
            _categoryRepoMock.Verify(r => r.Delete(It.IsAny<Category>()), Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }
    }
}

using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TaskPlanner.BLL;
using TaskPlanner.Domain;

namespace TaskPlanner.Tests
{
    [TestClass]
    public class TeamMemberServiceTests
    {
        private InMemoryRepository<TeamMember> _memberRepo = null!;
        private TeamMemberService _memberService = null!;

        [TestInitialize]
        public void Setup()
        {
            _memberRepo = new InMemoryRepository<TeamMember>();
            _memberService = new TeamMemberService(_memberRepo);
        }

        [TestMethod]
        public void AddMember_ShouldAddNewMember()
        {
            var m = _memberService.AddMember("Іван", "Іванов", "Dev", 40);

            Assert.IsNotNull(m);
            Assert.AreEqual(1, _memberRepo.GetAll().Count());
        }

        [TestMethod]
        public void AddMember_WithEmptyFirstName_ShouldThrow()
        {
            try
            {
                _memberService.AddMember("", "Іванов", "Dev", 40);
                Assert.Fail("Очікувався виняток DomainValidationException.");
            }
            catch (DomainValidationException)
            {
                // ок
            }
        }

        [TestMethod]
        public void SearchMembers_ByKeyword_ShouldFindByNameOrRole()
        {
            _memberService.AddMember("Іван", "Іванов", "Developer", 40);
            _memberService.AddMember("Петро", "Петров", "QA", 20);

            var devs = _memberService.SearchMembers("dev").ToList();

            Assert.AreEqual(1, devs.Count);
            Assert.AreEqual("Іван", devs[0].FirstName);
        }
    }
}

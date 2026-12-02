using System.IO;
using System.Text.Json;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class AssistantSkillsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "dock-skills-" + Guid.NewGuid().ToString("N"));
    public AssistantSkillsTests() => DockData.RootOverride = root;
    public void Dispose()
    {
        DockData.RootOverride = null;
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    private static AssistantSkill Draft(string name = "weekly-research", params string[] roles) => AssistantSkills.Draft(name,
        "Prepare the weekly research brief when asked.", "Compare the supplied evidence, cite the sources and identify unanswered questions.",
        roles.Length == 0 ? ["research"] : roles);

    [Fact]
    public void AssignmentsArePersistentAndDoNotExposeOtherRolesInstructions()
    {
        var skill = AssistantSkills.Save(Draft(), null);
        Assert.Equal(JsonSerializer.Serialize(skill), JsonSerializer.Serialize(AssistantSkills.All().Single()));
        Assert.Equal(2, AssistantSkills.For("research").Length);
        Assert.Single(AssistantSkills.For("casual"));
        Assert.Throws<ArgumentException>(() => AssistantSkills.Read("casual", skill.Name));
        Assert.DoesNotContain(skill.Name, AssistantSkills.Catalog("coding"));
        Assert.DoesNotContain(skill.Instructions, AssistantSkills.Prompt("research"));
        Assert.Contains(skill.Description, AssistantSkills.Prompt("research"));
        Assert.Contains(skill.Instructions, AssistantSkills.Markdown(AssistantSkills.Read("research", skill.Name)));
    }

    [Fact]
    public void StaleEditsAndDeletesCannotReplaceNewerSkills()
    {
        var first = AssistantSkills.Save(Draft(), null);
        var second = AssistantSkills.Save(AssistantSkills.Draft(first.Name, "Use for research or writing tasks.",
            first.Instructions, ["research", "writing"]), first.Updated);
        Assert.Throws<InvalidOperationException>(() => AssistantSkills.Save(first, first.Updated));
        Assert.Throws<InvalidOperationException>(() => AssistantSkills.Save(first, null));
        Assert.Throws<InvalidOperationException>(() => AssistantSkills.Remove(first.Name, first.Updated));
        Assert.Equal(2, AssistantSkills.All().Single().Roles.Length);
        AssistantSkills.Remove(second.Name, second.Updated);
        Assert.Empty(AssistantSkills.All());
        Assert.Single(AssistantSkills.For("research"));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("hello world")]
    [InlineData("Uppercase")]
    [InlineData("skill-creator")]
    [InlineData("trailing-")]
    public void InvalidNamesNeverCreateState(string name)
    {
        Assert.Throws<ArgumentException>(() => AssistantSkills.Save(Draft(name), null));
        Assert.Empty(AssistantSkills.All());
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public void InvalidInstructionsAndAssignmentsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => AssistantSkills.Draft("valid", "Valid description", "Too short", ["coding"]));
        Assert.Throws<ArgumentException>(() => AssistantSkills.Draft("valid", "Valid description", new('x', 12001), ["coding"]));
        Assert.Throws<ArgumentException>(() => AssistantSkills.Draft("valid", "Valid description", new('x', 50), ["unknown"]));
        Assert.Throws<ArgumentException>(() => AssistantSkills.Draft("valid", "Valid description", new('x', 50), []));
        Assert.Throws<ArgumentException>(() => AssistantSkills.Draft("valid", "Two\nlines", new('x', 50), ["coding"]));
    }

    [Fact]
    public async Task AgentReadsCreatorAndProposesACompleteSkillBeforeSaving()
    {
        var step = 0;
        var progress = new List<string>();
        var response = await DockAssistantTurn.RunAsync("research", "You are a researcher.", [(true, "Make a reusable research skill")],
            (instructions, turns, _) =>
            {
                Assert.Contains("skill-creator", instructions);
                if (step++ == 0) return Task.FromResult("{\"dock\":\"read\",\"tool\":\"skill_read\",\"name\":\"skill-creator\"}");
                Assert.Contains("workflow", turns.Last().Text);
                return Task.FromResult(JsonSerializer.Serialize(new { dock = "apply", actions = new[] { new { name = "skill_save", args = new
                {
                    name = "weekly-research", description = "Prepare a weekly evidence brief when requested.",
                    instructions = "Read the supplied sources, compare the evidence and prepare a concise brief with citations.", roles = new[] { "research", "writing" }
                } } } }));
            }, progress.Add, CancellationToken.None);
        Assert.Empty(AssistantSkills.All());
        var action = Assert.Single(response.Actions);
        Assert.Contains("citations", action.Preview);
        Assert.NotNull(response.Proposal);
        await action.Execute(CancellationToken.None);
        Assert.Equal("weekly-research", AssistantSkills.All().Single().Name);
        Assert.Contains(progress, text => text.Contains("skill-creator"));
    }

    [Fact]
    public async Task UsingAnAssignedSkillLoadsItsBodyOnlyWhenRequested()
    {
        var skill = AssistantSkills.Save(Draft(), null);
        var step = 0;
        var response = await DockAssistantTurn.RunAsync("research", "Research the supplied question.", [(true, "Use $weekly-research")],
            (instructions, turns, _) =>
            {
                Assert.DoesNotContain(skill.Instructions, instructions);
                if (step++ == 0) return Task.FromResult("{\"dock\":\"read\",\"tool\":\"skill_read\",\"name\":\"weekly-research\"}");
                Assert.Contains(skill.Instructions, turns.Last().Text);
                return Task.FromResult("Here is the brief.");
            }, _ => { }, CancellationToken.None);
        Assert.Equal("Here is the brief.", response.Text);
        Assert.Empty(response.Actions);
    }

    [Fact]
    public void CodingJobsAndMcpRespectAssignmentsAndExactInvocationNames()
    {
        var skill = AssistantSkills.Save(Draft("review-changes", "coding"), null);
        Assert.Contains(skill.Instructions, AssistantSkills.ForTask("coding", "Use $review-changes on the patch"));
        Assert.Empty(AssistantSkills.ForTask("coding", "Use $review-changes-extra"));
        Assert.Empty(AssistantSkills.ForTask("research", "Use $review-changes"));
        Assert.Contains(skill.Description, DockMcp.ReadSkills());
        Assert.Contains(skill.Instructions, DockMcp.ReadSkills(skill.Name));
        Assert.Throws<ArgumentException>(() => DockMcp.ReadSkills("unknown"));
    }

    [Fact]
    public void ExportIsASelfContainedSkillWithoutRoleOrStorageMetadata()
    {
        var skill = Draft();
        var markdown = AssistantSkills.Markdown(skill);
        Assert.StartsWith("---\nname: weekly-research\ndescription: ", markdown);
        Assert.EndsWith(skill.Instructions + "\n", markdown);
        Assert.DoesNotContain(root, markdown);
        Assert.DoesNotContain("Updated", markdown);
    }
}

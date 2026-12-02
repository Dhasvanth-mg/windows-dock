using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WindowsDock;

public partial class DashboardWindow
{
    private void ShowAssistantSkills(AssistantPersona persona)
    {
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(218) });
        layout.ColumnDefinitions.Add(new ColumnDefinition());
        var (window, _, _) = CreateDockPanel("Agent skills", persona.Name, 920, 0xE8A5, AssistantInk,
            backAction: ShowAssistantWidget, backLabel: $"Back to {persona.Name}", body: layout, height: 650, expandable: true);
        var rail = new DockPanel { Margin = new Thickness(0, 0, 18, 0) };
        layout.Children.Add(rail);
        var railTop = new StackPanel();
        var create = ActionButton("Create skill");
        railTop.Children.Add(create);
        var search = Field("Find a skill", 100);
        search.Tag = "Find a skill";
        search.Margin = new Thickness(0, 8, 0, 12);
        railTop.Children.Add(search);
        DockPanel.SetDock(railTop, Dock.Top);
        rail.Children.Add(railTop);
        var list = new StackPanel();
        rail.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden });
        var editor = new DockPanel();
        Grid.SetColumn(editor, 1);
        layout.Children.Add(editor);
        var footer = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        var feedback = Text("", 12, AssistantSecondary);
        feedback.TextWrapping = TextWrapping.Wrap;
        footer.Children.Add(feedback);
        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        footer.Children.Add(actions);
        DockPanel.SetDock(footer, Dock.Bottom);
        editor.Children.Add(footer);
        var form = new StackPanel();
        editor.Children.Add(new ScrollViewer { Content = form, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden });
        var heading = Text("Create a reusable skill", 19, AssistantInk, true);
        heading.Margin = new Thickness(0, 0, 0, 12);
        form.Children.Add(heading);
        var name = Field("Skill name", 63);
        name.Tag = "weekly-research";
        var description = Field("When to use this skill", 320);
        description.TextWrapping = TextWrapping.Wrap;
        description.MinHeight = 52;
        description.Tag = "Describe the task this skill handles";
        var instructions = Field("Skill instructions", AssistantSkills.InstructionLimit);
        instructions.AcceptsReturn = true;
        instructions.AcceptsTab = true;
        instructions.TextWrapping = TextWrapping.Wrap;
        instructions.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        instructions.MinHeight = 200;
        instructions.Tag = "Describe the workflow, useful context and expected result";
        form.Children.Add(Labeled("Name", name));
        form.Children.Add(Labeled("When to use it", description));
        form.Children.Add(Labeled("Instructions", instructions));
        var assignments = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        var roles = new Dictionary<string, CheckBox>();
        foreach (var role in AssistantSkills.Roles)
        {
            var label = role == "writing" ? "Scribe" : AssistantPersonas.All.First(p => p.Id == role).Name;
            var choice = new CheckBox { Content = label, Margin = new Thickness(0, 6, 16, 6) };
            AutomationProperties.SetName(choice, "Assign skill to " + label);
            roles[role] = choice;
            assignments.Children.Add(choice);
        }
        form.Children.Add(Text("Available to", 12, AssistantSecondary));
        form.Children.Add(assignments);
        AssistantSkill? current = null;
        var deleteArmed = false;
        var save = ActionButton("Save skill");
        var draft = QuietButton("Draft with " + persona.Name);
        var use = QuietButton("Use in chat");
        var export = QuietButton("Export SKILL.md");
        var remove = QuietButton("Delete skill");
        save.Click += (_, _) => Run(() =>
        {
            current = AssistantSkills.Save(AssistantSkills.Draft(name.Text, description.Text, instructions.Text,
                roles.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key)), current?.Updated);
            feedback.Text = "Saved. Assigned agents can use it in their next message.";
            DrawList();
            name.IsReadOnly = true;
            heading.Text = current.Name;
            use.IsEnabled = export.IsEnabled = remove.IsEnabled = true;
        });
        actions.Children.Add(save);
        draft.Click += (_, _) => Run(() =>
        {
            var brief = "Use $skill-creator to " + (current == null ? "create a reusable skill" : "improve $" + current.Name) + ".\n" +
                (name.Text.Length > 0 ? "Name: " + name.Text + "\n" : "") +
                "What I need: " + description.Text + "\n" +
                (instructions.Text.Length > 0 ? "My instructions so far:\n" + instructions.Text + "\n" : "") +
                "Assign to: " + string.Join(", ", roles.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key)) +
                ". Prepare the complete skill_save proposal for me to review.";
            PutSkillDraft(persona, brief);
        });
        actions.Children.Add(draft);
        use.Click += (_, _) => Run(() =>
        {
            if (current == null) throw new ArgumentException("Save the skill first.");
            if (!current.Roles.Contains(persona.Id)) throw new ArgumentException($"Assign it to {persona.Name} and save first.");
            PutSkillDraft(persona, "Use $" + current.Name + " for this task:\n");
        });
        actions.Children.Add(use);
        export.Click += (_, _) => Run(() =>
        {
            if (current == null) throw new ArgumentException("Save the skill first.");
            var dialog = new SaveFileDialog { Title = "Export " + current.Name, FileName = "SKILL.md", Filter = "Markdown skill|*.md" };
            if (dialog.ShowDialog(DialogOwner(window)) == true)
            {
                File.WriteAllText(dialog.FileName, AssistantSkills.Markdown(current));
                feedback.Text = "Exported. Agent assignments stay in the dock.";
            }
        });
        actions.Children.Add(export);
        remove.Click += (_, _) => Run(() =>
        {
            if (current == null || current.Name == AssistantSkills.Creator.Name) return;
            if (!deleteArmed) { deleteArmed = true; remove!.Content = "Confirm delete"; return; }
            AssistantSkills.Remove(current.Name, current.Updated);
            Load(null);
        });
        actions.Children.Add(remove);
        foreach (FrameworkElement button in actions.Children) button.Margin = new Thickness(0, 0, 12, 6);
        create.Click += (_, _) => Load(null);
        search.TextChanged += (_, _) => DrawList();
        Load(null);
        window.Show();

        void Run(Action action)
        {
            feedback.Text = "";
            try { action(); }
            catch (Exception error) when (DockActions.IsActionError(error)) { feedback.Text = error.Message; }
        }

        void Load(AssistantSkill? skill)
        {
            current = skill;
            deleteArmed = false;
            remove!.Content = "Delete skill";
            var builtIn = skill?.Name == AssistantSkills.Creator.Name;
            heading.Text = skill == null ? "Create a reusable skill" : skill.Name;
            name.Text = skill?.Name ?? "";
            description.Text = skill?.Description ?? "";
            instructions.Text = skill?.Instructions ?? "";
            name.IsReadOnly = skill != null;
            description.IsReadOnly = instructions.IsReadOnly = builtIn;
            foreach (var (role, check) in roles)
            {
                check.IsChecked = skill?.Roles.Contains(role) ?? role == persona.Id;
                check.IsEnabled = !builtIn;
            }
            save.Visibility = remove.Visibility = builtIn ? Visibility.Collapsed : Visibility.Visible;
            remove.IsEnabled = skill != null;
            export.IsEnabled = use.IsEnabled = skill != null;
            feedback.Text = builtIn ? "Built-in workflow. Ask any agent to create a skill, or start a draft here." :
                "Saved instructions are available only to the agents you choose.";
            DrawList();
        }

        void DrawList()
        {
            list.Children.Clear();
            foreach (var skill in new[] { AssistantSkills.Creator }.Concat(AssistantSkills.All()).Where(skill =>
                (skill.Name + " " + skill.Description).Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                var text = new StackPanel();
                var label = Text(skill.Name, 13, AssistantInk, current?.Name == skill.Name);
                label.TextTrimming = TextTrimming.CharacterEllipsis;
                text.Children.Add(label);
                text.Children.Add(Text(skill.Name == AssistantSkills.Creator.Name ? "Built-in · all agents" :
                    string.Join(", ", skill.Roles.Select(role => role == "writing" ? "Scribe" : AssistantPersonas.All.First(p => p.Id == role).Name)), 11, AssistantSecondary));
                var button = PlainButton(text, "Edit skill " + skill.Name, () => Load(skill));
                button.ToolTip = skill.Description;
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                button.Margin = new Thickness(0, 0, 0, 4);
                button.Background = current?.Name == skill.Name ? controlSelected : System.Windows.Media.Brushes.Transparent;
                list.Children.Add(button);
            }
        }
    }

    private void PutSkillDraft(AssistantPersona persona, string brief)
    {
        var slot = Array.FindIndex(AssistantPersonas.All, item => item.Id == persona.Id);
        var chat = assistantConversations[slot];
        var text = string.IsNullOrWhiteSpace(chat.Draft) ? brief : chat.Draft + "\n\n" + brief;
        if (text.Length > AssistantMessageLimit) throw new ArgumentException("Keep the draft under the message limit, or save and refer to the skill by name.");
        chat.Draft = text;
        DiscardAssistantPage();
        OpenAssistantConversation(slot);
    }
}

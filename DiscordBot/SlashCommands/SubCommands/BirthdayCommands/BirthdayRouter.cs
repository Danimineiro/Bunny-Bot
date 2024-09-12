using DiscordBot.SlashCommands.SubCommands.EmojiCommands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands.BirthdayCommands
{
    internal class BirthdayRouter : SubCommandRouter
    {
        public override string LogNameShort =>"Birthday Rtr";

        protected override string TopLevelCommandName => "Birthday";

        protected override ISubCommandHandler[] SubCommands { get; } =
    [
        new AddBDay(),
        new ListEmotes()
    ];

    }
}

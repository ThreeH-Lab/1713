using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Walks through one chat: hands out its steps one at a time, and after the player has picked
    /// an answer, the messages that answer brings before going on.
    /// </summary>
    public sealed class ChatRun
    {
        readonly ChatDef def;
        int index;
        List<ChatStep> reply;
        int replyIndex;

        public ChatRun(ChatDef chat) => def = chat;

        public ChatDef Chat => def;

        /// <summary>The step waiting for an answer, or null.</summary>
        public ChatStep Waiting { get; private set; }

        /// <summary>
        /// The next step: a message to show, or a choice to put to the player. Null at the end,
        /// and null while a choice is still waiting for its answer.
        /// </summary>
        public ChatStep Next()
        {
            if (Waiting != null) return null;
            if (reply != null)
            {
                if (replyIndex < reply.Count) return reply[replyIndex++];
                reply = null;
            }
            if (index >= def.steps.Count) return null;
            var step = def.steps[index++];
            if (step.IsChoice) Waiting = step;
            return step;
        }

        /// <summary>Answers the waiting choice. Returns the option taken, or null when there is none.</summary>
        public ChatOption Choose(int optionIndex)
        {
            if (Waiting == null || optionIndex < 0 || optionIndex >= Waiting.options.Count) return null;
            var option = Waiting.options[optionIndex];
            Waiting = null;
            reply = option.reply;
            replyIndex = 0;
            return option;
        }
    }
}

#nullable enable

using System;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// The end of one player intent, as <see cref="CommandSender"/> reports it: what was meant, under which request id, how it ended and
    /// after how many sends. Views show a message looked up by <see cref="Error"/>'s code, never a failure of their own making.
    /// </summary>
    public sealed class CommandOutcome
    {
        /// <summary>Creates an outcome; <see cref="CommandSender"/> is the only maker.</summary>
        internal CommandOutcome(CommandOutcomeKind kind, PendingCommand command, ApiError? error)
            : this(kind, command.Intent, command.RequestId, command.Attempts, error)
        {
        }

        /// <summary>Refuses an intent before the sender assigns a request id or starts a request.</summary>
        internal CommandOutcome(CommandIntent intent, ApiError error)
            : this(CommandOutcomeKind.Failed, intent, Guid.Empty, 0, error)
        {
        }

        /// <summary>Records the terminal outcome and the work the sender performed.</summary>
        private CommandOutcome(CommandOutcomeKind kind, CommandIntent intent, Guid requestId, int attempts, ApiError? error)
        {
            Kind = kind;
            Intent = intent;
            RequestId = requestId;
            Attempts = attempts;
            Error = error;
        }

        /// <summary>How the intent ended.</summary>
        public CommandOutcomeKind Kind { get; }

        /// <summary>What the player meant.</summary>
        public CommandIntent Intent { get; }

        /// <summary>The request id of the intent, shared across every send, or empty if refused before it was accepted by the sender.</summary>
        public Guid RequestId { get; }

        /// <summary>How many requests were sent for the intent, from zero to the policy maximum.</summary>
        public int Attempts { get; }

        /// <summary>Why a <see cref="CommandOutcomeKind.Failed"/> intent failed: the last error seen; null for the other kinds.</summary>
        public ApiError? Error { get; }

        /// <summary>Whether the server accepted the command.</summary>
        public bool IsSuccess => Kind == CommandOutcomeKind.Succeeded;
    }
}

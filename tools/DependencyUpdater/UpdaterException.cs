//
// Copyright (c) .NET Foundation and Contributors
// See LICENSE file in the project root for full license information.
//

namespace nanoFramework.Tools.DependencyUpdater;

/// <summary>
/// A condition that stops the update and has to be reported to the user.
/// </summary>
internal sealed class UpdaterException : Exception
{
    public UpdaterException(string message) : base(message)
    {
    }
}

using System;
using GodOfHaggling.Core;
using NUnit.Framework;

namespace GodOfHaggling.Tests.EditMode
{
    public class SkeletonTests
    {
        [Test]
        public void CoreAssembly_IsReachable_AndHasFiveVirtues()
        {
            Assert.AreEqual(5, Enum.GetValues(typeof(Virtue)).Length);
        }
    }
}

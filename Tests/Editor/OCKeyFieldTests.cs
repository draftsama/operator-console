#nullable enable

using NUnit.Framework;
using OperatorConsole.Editor;
using UnityEngine;

namespace OperatorConsole.Tests
{
    [TestFixture]
    internal sealed class OCKeyFieldTests
    {
        [TestCase(KeyCode.F1, "Function")]
        [TestCase(KeyCode.Q, "Letters")]
        [TestCase(KeyCode.Alpha5, "Digits")]
        [TestCase(KeyCode.PageDown, "Navigation")]
        [TestCase(KeyCode.KeypadEnter, "Numpad")]
        [TestCase(KeyCode.LeftControl, "Modifiers")]
        [TestCase(KeyCode.BackQuote, "Other")]
        public void UsableKeys_ListKeyboardKeysInTheirGroup(KeyCode key, string group)
        {
            CollectionAssert.Contains(OCKeyField.UsableKeys, key);
            Assert.AreEqual(group, OCKeyField.GroupOf(key));
        }

        [Test]
        public void UsableKeys_NamesParseBackToTheSameKey()
        {
            foreach (var key in OCKeyField.UsableKeys)
            {
                Assert.IsTrue(System.Enum.TryParse(key.ToString(), out KeyCode parsed), key.ToString());
                Assert.AreEqual(key, parsed);
            }
        }

        [TestCase(KeyCode.None)]
        [TestCase(KeyCode.Mouse0)]
        [TestCase(KeyCode.JoystickButton0)]
        public void UsableKeys_LeaveOutNonKeyboardKeys(KeyCode key) =>
            CollectionAssert.DoesNotContain(OCKeyField.UsableKeys, key);
    }
}

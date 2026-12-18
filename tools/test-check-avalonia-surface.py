"""Run with python -B tools/test-check-avalonia-surface.py."""

import importlib.util
from pathlib import Path
import unittest


spec = importlib.util.spec_from_file_location(
    "check_avalonia_surface", Path(__file__).with_name("check-avalonia-surface.py")
)
checker = importlib.util.module_from_spec(spec)
spec.loader.exec_module(checker)


class PublicTypeTests(unittest.TestCase):
    def test_file_namespace_ignores_nested_internal_and_decoy_strings(self):
        text = '''
            namespace AwA.FluentUI;
            // public struct FalseA;
            /* public enum FalseB {} */
            public class Real<T1, T2> {
                public string Quote = "namespace Wrong { public class FalseC }";
                public string Interpolated = $"{nameof(Real<,>)} {{{"public class FalseD"}}}";
                public string Verbatim = @"{ "" public enum FalseE }";
                public string Raw = """{ "public enum FalseF" }""";
                public class Nested {}
            }
            internal class Internal {}
            public readonly record struct Member(int Value);
        '''
        self.assertEqual(list(checker.public_types(text, "AwA.FluentUI")), [
            ("AwA.FluentUI", "Real", 2), ("AwA.FluentUI", "Member", 0),
        ])

    def test_nested_block_namespaces_and_aliases(self):
        text = """
            using Real = Other.LooksLikePublicType;
            namespace AwA {
                namespace FluentUI.Controls {
                    public partial class Real {}
                    public delegate (int Count, string Name) Capture<T>(T source);
                }
                namespace FluentUIBackup {
                    public class Excluded {}
                }
            }
        """
        self.assertEqual(list(checker.public_types(text, "AwA.FluentUI")), [
            ("AwA.FluentUI.Controls", "Real", 0), ("AwA.FluentUI.Controls", "Capture", 1),
        ])

    def test_file_with_multiple_declarations_and_escaped_identifiers(self):
        text = """
            namespace AwA.FluentUI.Avalonia;
            public enum @class { First }
            public interface I<T> {}
            public delegate System.Threading.Tasks.Task<T> Capture<T>(T item);
            public record class Model(int Value);
        """
        self.assertEqual(list(checker.public_types(text, "AwA.FluentUI.Avalonia")), [
            ("AwA.FluentUI.Avalonia", "class", 0), ("AwA.FluentUI.Avalonia", "I", 1),
            ("AwA.FluentUI.Avalonia", "Capture", 1), ("AwA.FluentUI.Avalonia", "Model", 0),
        ])


if __name__ == "__main__":
    unittest.main()


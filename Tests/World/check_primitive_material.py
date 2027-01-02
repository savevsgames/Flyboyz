"""Check all player sources, including editor-only previews in Presentation."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2] / 'Unity/Assets/Flyboyz'
HELPER = ROOT / 'Runtime/FlightPrimitive.cs'


class PrimitiveMaterial(unittest.TestCase):
    def test_only_helper_creates_shapes(self):
        violations = []
        for folder in ('Runtime', 'Presentation'):
            for path in (ROOT / folder).rglob('*.cs'):
                if path == HELPER:
                    continue
                for n, line in enumerate(path.read_text().splitlines(), 1):
                    if re.search(r'\b(CreatePrimitive|defaultMaterial)\b', line):
                        violations.append(f'{path.relative_to(ROOT)} line {n}')
        self.assertEqual(violations, [], 'Use FlightPrimitive.Make')

    def test_no_unity_objects_in_field_initializers(self):
        """Unity throws when a component makes these before Awake."""
        made = re.compile(r'^\s+(?:\[.*\] *)?(?:private|public|internal|protected)[^(){};]*= *new (?:MaterialPropertyBlock|Material|Mesh|GameObject|Texture2D|RenderTexture)\(')
        violations = [f'{path.relative_to(ROOT)} line {n}'
                      for folder in ('Runtime', 'Presentation') for path in (ROOT / folder).rglob('*.cs')
                      for n, line in enumerate(path.read_text().splitlines(), 1) if made.search(line)]
        self.assertEqual(violations, [], 'Create it in Awake or on first use')

    def test_bundled_lit_material(self):
        asset = ROOT / 'Runtime/Resources/FlyboyzPrimitive.mat'
        self.assertEqual(list(ROOT.rglob('Resources/FlyboyzPrimitive.mat')), [asset])
        self.assertIn('m_Shader: {fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}', asset.read_text())
        code = HELPER.read_text()
        self.assertIn('Resources.Load<Material>("FlyboyzPrimitive")', code)
        self.assertIn('surface.sharedMaterial = shared;', code)
        self.assertNotIn('defaultMaterial', code)


if __name__ == "__main__":
    unittest.main()

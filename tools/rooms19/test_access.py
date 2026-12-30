"""Run with python tools/rooms19/test_access.py using the packer's dependencies."""
import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

import pack


class RoomAccess(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.folder = self.root / 'source' / 'out'
        self.folder.mkdir(parents=True)

    def write(self, name, access):
        data = dict(name=name, access=access)
        (self.folder / (name + '.json')).write_text(json.dumps(data), encoding='utf-8')
        return name, data

    def test_existing_rooms_keep_order_and_metadata(self):
        lift = self.write('upper', {'way': 'lift'})
        fade = self.write('cafe', {'way': 'fade'})
        enabled = self.write('store', {'way': 'fade', 'enabled': True})
        (self.folder / 'cafe.npz').touch()
        self.assertEqual(pack.read_rooms(self.folder), [fade, enabled, lift])

    def test_public_door_contract(self):
        for kind in ('hinge', 'sliding'):
            room = self.write('shop', {'way': 'walk', 'doorType': kind})
            self.assertEqual(pack.read_rooms(self.folder), [room])
        for bad in ({'way': 'walk'}, {'way': 'walk', 'doorType': 'lift'},
                    {'way': 'walk', 'doorType': 'hinge', 'enabled': False}):
            self.write('shop', bad)
            with self.assertRaisesRegex(ValueError, 'shop.json'):
                pack.read_rooms(self.folder)

    def test_unknown_or_disabled_is_never_a_fade(self):
        for access in [None, {}, {'way': 'disabled'}, {'way': 'other'},
                       {'way': 'lift', 'enabled': False}, {'way': 'fade', 'enabled': False},
                       {'way': 'fade', 'enabled': 'false'}, {'way': 'fade', 'enabled': 1}]:
            with self.subTest(access=access):
                self.write('cafe', access)
                with self.assertRaisesRegex(ValueError, 'cafe.json'):
                    pack.read_rooms(self.folder)

    def test_last_closed_room_stops_export_before_any_mesh_or_output(self):
        self.write('a', {'way': 'fade'})
        self.write('z', {'way': 'disabled', 'enabled': False, 'proposed_way': 'fade'})
        script = self.root / 'tools' / 'rooms19' / 'pack.py'
        script.parent.mkdir(parents=True)
        script.write_bytes(Path(pack.__file__).read_bytes())
        result = subprocess.run([sys.executable, str(script), str(self.folder.parent),
                                 str(self.root / 'geo')], capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('z.json: disabled or unsupported access', result.stderr)
        self.assertFalse((self.root / 'Assets').exists())


if __name__ == '__main__':
    unittest.main()

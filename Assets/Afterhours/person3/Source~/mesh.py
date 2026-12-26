"""Geometry, UVs and skin weights of a Rocketbox FBX, in bind-pose world space.

World space is the FBX file's own: centimetres. axes() gives which way is up,
forward and left, so the other scripts need not care."""
import numpy as np
import fbx


class Mesh:
    def __init__(self, path):
        self.version, self.roots, self.tail = fbx.read(path)
        objects = next(n for n in self.roots if n.name == "Objects")
        links = next(n for n in self.roots if n.name == "Connections")
        parents = {}
        for c in links.all("C"):
            parents.setdefault(c.props[1][1], []).append(c.props[2][1])
        geo = objects.child("Geometry")
        self.geo = geo
        local = np.array(geo.child("Vertices").value()).reshape(-1, 3)
        index = geo.child("PolygonVertexIndex").value()
        polys, current, corner = [], [], []
        for k, i in enumerate(index):
            current.append((i if i >= 0 else ~i, k))
            if i < 0:
                for t in range(1, len(current) - 1):
                    tri = (current[0], current[t], current[t + 1])
                    polys.append(len(corner))
                    corner.append(tri)
                current = []
        self.tri = np.array([[v for v, _ in t] for t in corner])
        self.loop = np.array([[l for _, l in t] for t in corner])
        # polygon number of each triangle
        ends = np.cumsum([1 if i < 0 else 0 for i in index])
        self.tri_poly = np.array([ends[l] - (1 if index[l] < 0 else 0) for l in self.loop[:, 0]])
        mats = geo.child("LayerElementMaterial").child("Materials").value()
        self.tri_mat = np.array([mats[p] if len(mats) > 1 else mats[0] for p in self.tri_poly])
        uvl = geo.child("LayerElementUV")
        uv = np.array(uvl.child("UV").value()).reshape(-1, 2)
        uvi = np.array(uvl.child("UVIndex").value())
        self.uv = uv[uvi[self.loop]]

        names = {}
        for n in objects.kids:
            names[n.props[0][1]] = n.props[1][1].split(b"\x00")[0].decode()
        skin = next(n for n in objects.all("Deformer") if n.props[2][1] == b"Skin")
        clusters = [n for n in objects.all("Deformer") if n.props[2][1] == b"Cluster"]
        children = {}
        for c in links.all("C"):
            children.setdefault(c.props[2][1], []).append(c.props[1][1])
        self.bones, self.bone_pos = [], []
        weights = []
        mesh_global = None
        for cl in clusters:
            bone = next(i for i in children[cl.props[0][1]] if i in names)
            link = np.array(cl.child("TransformLink").value()).reshape(4, 4).T
            rel = np.array(cl.child("Transform").value()).reshape(4, 4).T
            if mesh_global is None:
                mesh_global = link @ rel
            w = np.zeros(len(local))
            if cl.child("Indexes"):
                w[cl.child("Indexes").value()] = cl.child("Weights").value()
            self.bones.append(names[bone])
            self.bone_pos.append(link[:3, 3])
            weights.append(w)
        self.skin = skin
        self.weights = np.array(weights).T
        self.weights /= np.maximum(self.weights.sum(1, keepdims=True), 1e-9)
        self.bone_pos = np.array(self.bone_pos)
        self.matrix = mesh_global
        self.pos = local @ mesh_global[:3, :3].T + mesh_global[:3, 3]
        ln = geo.child("LayerElementNormal")
        assert ln.child("MappingInformationType").value() == b"ByPolygonVertex"
        assert ln.child("ReferenceInformationType").value() == b"Direct"
        self.loop_normal = np.array(ln.child("Normals").value()).reshape(-1, 3)

    def bone(self, name):
        return self.bone_pos[self.bones.index(name)]

    def weight(self, *parts):
        """Total weight of every bone whose name contains one of the parts."""
        cols = [i for i, n in enumerate(self.bones) if any(p in n for p in parts)]
        return self.weights[:, cols].sum(1)

    def axes(self):
        up = self.bone("Bip01 Head") - self.bone("Bip01 Pelvis")
        left = self.bone("Bip01 L UpperArm") - self.bone("Bip01 R UpperArm")
        up = np.eye(3)[np.argmax(abs(up))] * np.sign(up[np.argmax(abs(up))])
        left = np.eye(3)[np.argmax(abs(left))] * np.sign(left[np.argmax(abs(left))])
        toe = self.bone("Bip01 L Toe0") - self.bone("Bip01 L Foot")
        fwd = np.cross(left, up)
        fwd *= np.sign(fwd @ toe)
        return up, fwd, left

    def body_coords(self, p=None):
        """(left, forward, up) in centimetres, floor at 0."""
        up, fwd, left = self.axes()
        p = self.pos if p is None else p
        return np.stack([p @ left, p @ fwd, p @ up - (self.pos @ up).min()], -1)

    def vertex_normals(self, pos=None):
        pos = self.pos if pos is None else pos
        # Weld by position so UV seams stay closed.
        _, weld = np.unique(np.round(self.pos, 4), axis=0, return_inverse=True)
        weld = weld.reshape(-1)
        a, b, c = (pos[self.tri[:, i]] for i in range(3))
        face = np.cross(b - a, c - a)
        n = np.zeros((weld.max() + 1, 3))
        for i in range(3):
            np.add.at(n, weld[self.tri[:, i]], face)
        n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        return n[weld]

    def save(self, path, pos):
        """Write the source file with new world positions and matching normals."""
        inv = np.linalg.inv(self.matrix)
        local = pos @ inv[:3, :3].T + inv[:3, 3]
        old = np.array(self.geo.child("Vertices").value()).reshape(-1, 3)
        moved = np.linalg.norm(pos - self.pos, axis=1) > 1e-4
        old[moved] = local[moved]
        v = self.geo.child("Vertices")
        v.props[0] = (v.props[0][0], old.ravel().tolist(), v.props[0][2])
        # Turn each stored normal by the change of the smooth normal, keeping hard edges.
        rot = inv[:3, :3].T
        a, b = self.vertex_normals(), self.vertex_normals(pos)
        a = a @ np.linalg.inv(rot)
        b = b @ np.linalg.inv(rot)
        a /= np.maximum(np.linalg.norm(a, axis=1, keepdims=True), 1e-9)
        b /= np.maximum(np.linalg.norm(b, axis=1, keepdims=True), 1e-9)
        normals = self.loop_normal.copy()
        for k in range(len(self.tri)):
            for j in range(3):
                i, l = self.tri[k, j], self.loop[k, j]
                if np.abs(a[i] - b[i]).max() > 1e-5:
                    n = self.loop_normal[l] + (b[i] - a[i])
                    normals[l] = n / max(np.linalg.norm(n), 1e-9)
        ln = self.geo.child("LayerElementNormal").child("Normals")
        ln.props[0] = (ln.props[0][0], normals.ravel().tolist(), ln.props[0][2])
        fbx.write(path, self.version, self.roots, self.tail)

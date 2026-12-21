"""01_H35_Closeups/render_closeups.py를 그대로 쓰고, 입력 그림과 맞춘 정면 구도만 바꿔 렌더한다.
blender -b --factory-startup FILE.blend --python render_parts.py -- --collection H3.5 --out clay --overwrite"""
import os, re
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "01_H35_Closeups", "render_closeups.py"), encoding="utf-8").read()
parts = {
    "eye":          ((.341, .15, .687), 0, 0, .17, 200),
    "ear":          ((.262, .45, .885), 0, 0, .27, 200),
    "patch_purple": ((.667, .30, .844), 0, 0, .16, 200),
    "patch_blue":   ((.385, .20, .415), 0, 0, .13, 200),
    "patch_orange": ((.669, .20, .412), 0, 0, .13, 200),
    "hand":         ((.905, .45, .513), 0, 0, .21, 200),
}
src = re.sub(r"\nmain\(\)\s*$", "\nSHOTS = " + repr(parts) + "\nmain()\n", src)
# 몸 오른쪽에 있는 부위는 그늘지지 않게 조명을 좌우로 뒤집는다
src = src.replace("direction(az + daz, lel)", "direction(az + (-daz if n in ('patch_purple', 'patch_orange', 'hand') else daz), lel)")
exec(compile(src, "render_closeups.py", "exec"))

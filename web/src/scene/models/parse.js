// Reads the binary models written by art/blender/export_web.py.
import * as THREE from 'three';

const MAGIC = 0x314c4853, // 'SHL1'
  HEADER_BYTES = 20;

export function parseModel(buffer) {
  const [magic, vertexCount, solidIndices, glassIndices] = new Uint32Array(buffer, 0, 4);
  if (magic !== MAGIC) throw new Error('모델 파일이 아닙니다');
  const scale = new Float32Array(buffer, 16, 1)[0];
  let offset = HEADER_BYTES;
  const take = (ArrayType, length) => {
    const array = new ArrayType(buffer, offset, length);
    offset += array.byteLength;
    return array;
  };
  const attribute = (ArrayType, normalised) =>
    new THREE.BufferAttribute(take(ArrayType, vertexCount * 4), 4, normalised);
  const attributes = {
    position: attribute(Int16Array, true),
    normal: attribute(Int8Array, true),
    tint: attribute(Uint8Array, true),
    look: attribute(Uint8Array, false),
    cell: attribute(Uint8Array, true),
  };
  const geometry = (indexCount) => {
    const result = new THREE.BufferGeometry();
    for (const name in attributes) result.setAttribute(name, attributes[name]);
    result.setIndex(new THREE.BufferAttribute(take(Uint32Array, indexCount), 1));
    result.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1.75); // positions are normalised to +-1
    return result;
  };
  return { scale, solid: geometry(solidIndices), glass: glassIndices ? geometry(glassIndices) : null };
}

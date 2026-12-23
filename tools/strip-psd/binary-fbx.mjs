// Reads and writes binary FBX 7.x for strip-psd.mjs. A record that stays keeps its name and property bytes, so only
// the offsets where records end and the padding of the footer are worked out again.

const HEADER_LENGTH = 27;
const VERSION_OFFSET = 23;
const MAGIC = 'Kaydara FBX Binary';
/** From this version on, the three numbers in a record header take 8 bytes each instead of 4. */
const WIDE_VERSION = 7500;
const FOOTER_ID_LENGTH = 16;
/** The footer's version, 120 zeros and closing magic, which are written back as they were. */
const FOOTER_TAIL_LENGTH = 140;
/** The 4 zeros that sit between the footer's padding and its tail. */
const FOOTER_GAP_LENGTH = 4;
/** The zeros that pad a footer reach the next 16-byte boundary, counting from the id's end plus this many bytes. */
const FOOTER_LEADS = [0, FOOTER_GAP_LENGTH];

/** The zeros that pad a footer starting `length` bytes in: up to the next boundary, and 16 when already on one. */
const footerPadding = (length, lead) => 16 - ((length + lead) % 16);

/** The lead whose padding the footer of a model uses, since tools that write FBX files do not agree on one. */
function footerLead(bodyLength, footer) {
  const padding = footer.length - FOOTER_ID_LENGTH - FOOTER_GAP_LENGTH - FOOTER_TAIL_LENGTH;
  const lead = FOOTER_LEADS.find((each) => padding === footerPadding(bodyLength + FOOTER_ID_LENGTH, each));
  if (lead === undefined) throw new Error('the footer is padded in a way this reader does not know');
  return lead;
}

const wordSize = (version) => (version >= WIDE_VERSION ? 8 : 4);
/** A record header is three numbers and the length of the name. An all-zero header ends a list of records. */
const headerSize = (version) => wordSize(version) * 3 + 1;

function readWord(bytes, at, version) {
  return version >= WIDE_VERSION ? Number(bytes.readBigUInt64LE(at)) : bytes.readUInt32LE(at);
}

function writeWord(bytes, at, value, version) {
  if (version >= WIDE_VERSION) bytes.writeBigUInt64LE(BigInt(value), at);
  else bytes.writeUInt32LE(value, at);
}

/** The record that starts at byte `at`, or null for the all-zero header that ends a list. */
function readNode(bytes, at, version) {
  const word = wordSize(version);
  const end = readWord(bytes, at, version);
  if (end === 0) return null;
  const nameStart = at + headerSize(version);
  const propsStart = nameStart + bytes[at + word * 3];
  const propsEnd = propsStart + readWord(bytes, at + word * 2, version);
  const node = {
    name: bytes.toString('latin1', nameStart, propsStart),
    count: readWord(bytes, at + word, version),
    props: bytes.subarray(propsStart, propsEnd),
    children: [],
    terminated: false,
    end,
  };
  let cursor = propsEnd;
  while (cursor < end && !node.terminated) {
    const child = readNode(bytes, cursor, version);
    node.terminated = child === null;
    cursor = child ? child.end : cursor + headerSize(version);
    if (child) node.children.push(child);
  }
  if (cursor !== end) throw new Error(`bad record ${node.name} at byte ${at}`);
  return node;
}

export function parse(bytes) {
  if (bytes.toString('latin1', 0, MAGIC.length) !== MAGIC) throw new Error('not a binary FBX');
  const version = bytes.readUInt32LE(VERSION_OFFSET);
  const nodes = [];
  let cursor = HEADER_LENGTH;
  for (let node = readNode(bytes, cursor, version); node; node = readNode(bytes, cursor, version)) {
    nodes.push(node);
    cursor = node.end;
  }
  const bodyLength = cursor + headerSize(version);
  const footer = bytes.subarray(bodyLength);
  const lead = footerLead(bodyLength, footer);
  return { version, header: bytes.subarray(0, HEADER_LENGTH), nodes, footer, footerLead: lead };
}

/** The bytes of `nodes` when they start at byte `offset` of the file, since each record states where it ends. */
function listBytes(nodes, offset, version) {
  const parts = [];
  let at = offset;
  for (const node of nodes) {
    const bytes = nodeBytes(node, at, version);
    parts.push(bytes);
    at += bytes.length;
  }
  return Buffer.concat(parts);
}

function nodeBytes(node, offset, version) {
  const word = wordSize(version);
  const head = Buffer.alloc(headerSize(version));
  const name = Buffer.from(node.name, 'latin1');
  const childrenStart = offset + head.length + name.length + node.props.length;
  const children = listBytes(node.children, childrenStart, version);
  const terminator = Buffer.alloc(node.terminated ? head.length : 0);
  writeWord(head, 0, childrenStart + children.length + terminator.length, version);
  writeWord(head, word, node.count, version);
  writeWord(head, word * 2, node.props.length, version);
  head[word * 3] = name.length;
  return Buffer.concat([head, name, node.props, children, terminator]);
}

export function serialize(doc) {
  const list = listBytes(doc.nodes, doc.header.length, doc.version);
  const body = Buffer.concat([doc.header, list, Buffer.alloc(headerSize(doc.version))]);
  // The footer is an id, zeros up to a 16-byte boundary (16 of them when already on one), 4 more zeros and the tail.
  // A model read from a file keeps the boundary its file counts to (`footerLead`); a new one counts from the id's end.
  const id = doc.footer.subarray(0, FOOTER_ID_LENGTH);
  const padding = footerPadding(body.length + id.length, doc.footerLead ?? 0);
  const zeros = Buffer.alloc(padding + FOOTER_GAP_LENGTH);
  return Buffer.concat([body, id, zeros, doc.footer.subarray(-FOOTER_TAIL_LENGTH)]);
}

/** One reader for each property type the strip meets: a string, a 64-bit id and a 32-bit count. */
const READERS = {
  S: (props, at) => {
    const next = at + 4 + props.readUInt32LE(at);
    return { value: props.toString('latin1', at + 4, next), next };
  },
  L: (props, at) => ({ value: props.readBigInt64LE(at), next: at + 8 }),
  I: (props, at) => ({ value: props.readInt32LE(at), next: at + 4 }),
};

/** The value of property `index` of `node`. A type with no reader stops the run. */
export function property(node, index = 0) {
  let read = { next: 0 };
  for (let i = 0; i <= index; i += 1) {
    const reader = READERS[String.fromCharCode(node.props[read.next])];
    if (!reader) throw new Error(`${node.name}: cannot read property ${i}`);
    read = reader(node.props, read.next + 1);
  }
  return read.value;
}

/** Overwrites the 32-bit count that is the first property of `node`. */
export function setCount(node, value) {
  const props = Buffer.from(node.props);
  if (String.fromCharCode(props[0]) !== 'I') throw new Error(`${node.name} is not a 32-bit count`);
  props.writeInt32LE(value, 1);
  node.props = props;
}

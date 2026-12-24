import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { Script } from "node:vm";
import { configurePetSession } from "../lib/session-policy.js";

test("DSH 0.3 sets the preset on the newly created session", async () => {
  const invoke = async (namespace, method, request, signal) => {
    assert.deepEqual([namespace, method, request], ["permissionPresets", "set", {sessionId:"new", preset:"workspace-write"}]);
    assert.ok(signal instanceof AbortSignal);
    return {currentValue: "workspace-write"};
  };
  await configurePetSession("new", invoke, {execute(){ assert.fail(); }}, {});
});

test("a rejection, incorrect selection or missing result blocks admission", async () => {
  let fallback = 0;
  const commands = { execute(a,b,c) { fallback++; return {kind:"success"}; } };
  for (const reply of [undefined, {currentValue:"danger-full-access"}, {currentValue:"custom"}]) {
    await assert.rejects(configurePetSession("new", async () => reply, commands, {}));
  }
  await assert.rejects(configurePetSession("new", async () => { throw Error("denied"); }, commands, {}), /denied/);
  assert.equal(fallback, 0);
});

test("legacy commands use session id, line and signal", async () => {
  await configurePetSession("old", assert.fail, {execute(id, line, signal) {
    assert.equal(id,"old");
    assert.equal(line,"/permission workspace-write");
    assert.ok(signal instanceof AbortSignal);
    return {kind:"success"};
  }});
});

const source = readFileSync(new URL("../assets/neutralino/resources/index.html", import.meta.url), "utf8").split("<script>")[1].split("</script>")[0];
test("frontend syntax and cancelled drag notify the host exactly once", () => {
  new Script(source);
  const emitted = [];
  const released = [];
  const stop = new Script(`
    let dragging = true, dragStartedAt = 1, dragStart = {pointerId: 22, moved: true};
    ${source.slice(source.indexOf("function endDrag("),source.indexOf("canvas.addEventListener('pointerup'"))}
    endDrag`).runInNewContext({
      canvas: {releasePointerCapture(id) { released.push(id); }},
      Neutralino: {events: {broadcast(name) { emitted.push(name); }}}
    });
  stop(true);
  stop(true);
  assert.deepEqual(emitted, ["pet.dragEnd"]);
  assert.deepEqual(released, [22]);
});

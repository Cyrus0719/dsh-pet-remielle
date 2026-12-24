import test from "node:test";
import {readFileSync} from "node:fs";
import {Script} from "node:vm";
import assert from "node:assert/strict";
const script=readFileSync(new URL("../assets/neutralino/resources/index.html",import.meta.url),"utf8");
test("normal drag persists position without opening chat",()=>{
 const events=[];
 new Script(`
 let dragging=true,dragStartedAt=1,dragStart={pointerId:5,moved:true};
 const petAnchor={x:100,y:200},chatOpen=false;
 ${script.slice(script.indexOf("function endDrag("),script.indexOf("canvas.addEventListener('pointerup'"))}
 endDrag(false);`).runInNewContext({canvas:{releasePointerCapture(n){events.push(n)}},Neutralino:{events:{broadcast(name){events.push(name)}}}});
 assert.deepEqual(events,[5,"pet.dragEnd","pet.drag"]);
});

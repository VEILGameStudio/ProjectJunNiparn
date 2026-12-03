# ข้อเสนอเปลี่ยนดีไซน์: รูปตัวละครในบทสนทนาแบบ Full
ผู้ขอ: nasrintohmi2004-dev (issue #75)   วันที่: 2026-12-03
อยากให้เกมเป็นแบบไหน: ตอนคุยกับคุณยาย หน้าต่างบทสนทนา Full ต้องโชว์รูปคุณยายด้วย (ไม่ใช่แค่รูปภวิน) และ NPC ตัวใหม่ในอนาคตใช้ได้โดยไม่ต้องเขียนโค้ดเพิ่ม
ติดกฎข้อไหน: การแก้ไฟล์ [Oak] (CLAUDE.md §5): Scripts/Dialogue/, Scripts/UI/FullDialogueUI.cs, Prefabs/UI/UIRoot.prefab (ไม่ได้ชนกฎล็อกในดีไซน์ แต่เป็นงาน type F)
ทำไมกฎนี้มีอยู่: core ต้องแก้โดย Oak เท่านั้น ส่วนดีไซน์ Full dialogue (CLAUDE.md §7) กำหนดไว้แล้วว่า "รูปบนสองข้างจอ ผู้เล่นอยู่ซ้ายเสมอ อีกคนอยู่ขวาเสมอ คนพูดสว่าง อีกคนมืด" ข้อเสนอนี้จึงทำให้โค้ดตรงกับ spec
ทางเลือกที่ทำได้ตอนนี้: เตรียมรูป portrait (PNG พื้นหลังโปร่งใส ขนาดเท่ารูปภวิน) ของคุณยายและ NPC ไว้ใน Art/Sprites/Shared/ ระหว่างรอ ห้ามวางรูปคุณยายใน UIRoot เอง เพราะรูปจะค้างทุกบทสนทนา
ถ้า Oak อนุมัติ ต้องแก้อะไรบ้าง:
1. เพิ่ม ScriptableObject `CharacterData` (id, ชื่อ localized, portrait sprite, ติ๊กได้ว่าเป็นผู้เล่นหรือไม่) ใน Data/ — id ห้ามเปลี่ยนหลังมี save
2. DialogueLine: เพิ่มช่อง `character` (อ้าง CharacterData) และเพิ่ม `character` ใน JSON ของ writer + importer (Dialogue/Editor) หา asset จาก id
3. FullDialogueUI: แสดงรูปผู้เล่นซ้าย รูปอีกคนขวา คนพูดสว่าง อีกคนหรี่ ทำฟังก์ชันเลือกฝั่งเป็น public static เพื่อเทสต์ได้ (ไม่มีรูป = ซ่อนช่องนั้น ไม่ error)
4. UIRoot.prefab (หรือ nested prefab ของ Full dialogue): เพิ่ม Image ซ้าย/ขวา และย้ายรูปภวินที่วางไว้เองในที่เดิมมาใช้ระบบนี้
5. EditMode test ของการเลือกฝั่ง และ test ว่า importer อ่าน character ได้
6. รูปที่วาดตอนนี้ (เช่น ภวิน) อาจต้องใช้ CharacterData ผูกใหม่ทีละบรรทัด; ประมาณงานปานกลาง (ครึ่งวันถึงหนึ่งวัน)
ความเสี่ยง: DialogueLine เป็นข้อมูลเก่าที่มีอยู่แล้ว เพิ่มช่องใหม่ไม่ทำให้ asset เก่าพัง (ช่องว่าง = พฤติกรรมเดิม) แต่ต้องรีไฟล์ JSON/importer ให้เข้ากัน; แก้ UIRoot ต้องระวังไม่ให้ scene override prefab (UIOverrideGuard)
คำถามถึง Oak: (a) CharacterData ควรเป็นข้อมูลแยก หรือใส่ portrait ใน DialogueLine ตรงๆ? (b) ถ้าคุยกับ NPC หลายคนในบทเดียว ให้ฝั่งขวาเปลี่ยนรูปตามคนพูดใช่ไหม?

# โครงสร้าง Gameplay ที่มีอยู่

โค้ดเกมแบ่งเป็นระบบร่วมและข้อมูล/การเล่นเฉพาะประเทศ โดยคงโครงสร้างเดิมไว้เพื่อรักษา scene และ prefab references:

- `Shared/Core` เก็บ country catalog, นิยามและสถานะอุปกรณ์, หน้าตั้ง counter และตัวคำนวณเมนู
- `Shared/Economy` เก็บเวลา/ผลกะและ snapshot ที่ใช้ล็อกข้อมูลของกะ
- `Shared/Customers` เก็บการเกิดลูกค้า คิว การรอ และการส่งออเดอร์
- `Assets/Data/MainGame/Countries/<Country>` เก็บ gameplay definition, equipment และ recipe ScriptableObject ของประเทศนั้น
- `Assets/Scripts/MainGame/Countries/<Country>/Gameplay` เก็บสถานีและการทำอาหารเฉพาะประเทศ

## ตั้งค่าอุปกรณ์

1. สร้าง `CounterEquipmentDefinition` ใน `Assets/Data/MainGame/Countries/<Country>/Equipment` แล้วกำหนด ID, ชื่อ, ราคา, icon, ชื่อ GameObject และชื่อ marker ให้ตรงกับของใน scene
2. กำหนด `Required Equipment Ids` สำหรับเงื่อนไขการซื้อ/ติดตั้ง และ `Capabilities` สำหรับสิ่งที่อุปกรณ์ทำได้
3. เพิ่ม equipment asset ใน `CountryGameplayDefinition.Counter Equipment` และกำหนดราคา/เงื่อนไขซื้อใน asset นั้น
4. ใน Adjust Counter scene ใช้การ์ดที่วางเองและ `ObjCardComponent`; ผูก popup ของอุปกรณ์กับ `EquipmentPurchasePopup`
5. สถานะ owned/installed เก็บด้วย stable equipment ID แยกตาม user และ country ส่วน installed equipment เปิด GameObject ที่ตำแหน่งซึ่งจัดไว้ใน scene

ระบบปัจจุบันเป็นการติดตั้งลงตำแหน่งที่ scene จัดไว้ ไม่มีการลาก ย้าย หรือหมุนอุปกรณ์ร้านค้า ตำแหน่งเหล่านี้ไม่เกี่ยวกับการลากแก้ว/portafilter ใน gameplay scene

## ตั้งค่าเมนูและเริ่มกะ

1. เพิ่มความสามารถให้ equipment เช่น `GrindCoffee` หรือ `AddMilk`
2. กำหนด `CountryRecipeData.Required Capabilities` ให้แต่ละสูตร สูตรที่ยังไม่มี capability list จะใช้ `requiredEquipmentIds` เดิมเพื่อรองรับข้อมูลเก่า
3. `MenuAvailabilityService` คำนวณสูตรที่พร้อมขายจากอุปกรณ์ติดตั้งและ pool ตามวัน; ปุ่ม Start Shift ใช้ผลชุดเดียวกัน
4. ตอนเริ่มกะ `DayManager` สร้าง `ShiftSnapshot`; ลูกค้าทุกคนในกะสุ่มออเดอร์จากชุดนั้น แม้สถานะร้านภายหลังจะเปลี่ยน
5. `GameFlowStateStore` เปลี่ยนสถานะ Preparing → InShift → ShiftResult และกันการซื้อ/ติดตั้ง/เปลี่ยนประเทศระหว่างกะ

การทำเครื่องดื่มยังใช้ `Gameplay/Recipes/RecipeManager` และ station/slot scripts ที่มีอยู่ ส่วนลูกค้าและคิวใช้ `Shared/Customers`; เงินและการ sync/save ใช้ `Shared/Economy/CoinManager` และ state stores เดิม

## เพิ่มประเทศ

สร้าง data assets ในโฟลเดอร์ประเทศใหม่ แล้วเพิ่ม `CountryGameplayDefinition` เข้า `Assets/Data/MainGame/CountryGameplayCatalog.asset` ตั้งชื่อ gameplay/setup scenes และใส่ scenes ใน Build Settings ตรวจให้ recipe capabilities มี equipment ที่ให้ capability นั้น และให้ GameObject/marker names ตรงกับ scene ของประเทศ

// Exp3 names must match Model.model3.json FileReferences.Expressions.Name
export const EXPRESSIONS={
  neutral:{name:'清除表情', file:'neutral'},
  smile:{name:'爱心眼', file:'爱心眼'},
  angry:{name:'黑脸', file:'黑脸'},
  troubled:{name:'困扰', file:'＞＜'},
  blush:{name:'脸红', file:'脸红'},
  '爱心眼':{name:'爱心眼', file:'爱心眼'},
  '黑脸':{name:'黑脸', file:'黑脸'},
  '＞＜':{name:'困扰', file:'＞＜'},
  '脸红':{name:'脸红', file:'脸红'},
  '流泪':{name:'流泪', file:'流泪'},
  '流冷汗':{name:'流冷汗', file:'流冷汗'},
  '圈圈眼':{name:'圈圈眼', file:'圈圈眼'},
  '屑屑眼':{name:'屑屑眼', file:'屑屑眼'},
  '兔牙':{name:'兔牙', file:'兔牙'},
  '加载':{name:'加载', file:'加载'},
  '钢盆':{name:'钢盆', file:'钢盆'},
  '黑框眼镜':{name:'黑框眼镜', file:'黑框眼镜'},
  '单片眼镜':{name:'单片眼镜', file:'单片眼镜'},
  '竖食指开':{name:'竖食指开', file:'竖食指开'},
  '竖食指关':{name:'竖食指关', file:'竖食指关'},
  '前倾':{name:'前倾', file:'前倾'},
  '中号':{name:'中号', file:'中号'},
  '小号':{name:'小号', file:'小号'},
  '大号':{name:'大号', file:'大号'},
  '默认体型':{name:'默认体型', file:'默认体型'},
  '体型1':{name:'体型1', file:'体型1'},
  '体型2':{name:'体型2', file:'体型2'},
  '尾巴开关':{name:'尾巴开关', file:'尾巴开关'},
  '胸口衣服':{name:'胸口衣服', file:'胸口衣服'},
  '脱鞋':{name:'脱鞋', file:'脱鞋'},
  '裙子切换':{name:'裙子切换', file:'裙子切换'},
};

export function autoExpression(s){
  const n=s.needs;
  if(n.anger>60)return '黑脸';
  if((n.cramps>45&&s.cycle.day<=s.cycle.bleedDays)||n.pain>50||n.bowel>65||n.worry>60||n.urine>70)return '＞＜';
  if(n.shame>40)return '脸红';
  if(n.thirst>70||n.fatigue>70)return '流冷汗';
  if(n.joy>65)return '爱心眼';
  return null;
}

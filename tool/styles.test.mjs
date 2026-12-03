import test from 'node:test';
import assert from 'node:assert/strict';
import {parseSearchIntent,STYLE_FEATURES,FABRIC_FEATURES,SEARCH_FEATURES} from './intent.mjs';
import {searchBrand} from './engine.mjs';
import {createJob,MAX_BRANDS_PER_JOB} from './jobs.mjs';
import {memoryBucket} from './test-bucket.mjs';

test('removed style terms do not add filters or displace garment and fabric requirements',()=>{
 assert.equal(STYLE_FEATURES.length,0);assert.equal(SEARCH_FEATURES.length,83);assert.equal(FABRIC_FEATURES.length,83);
 const i=parseSearchIntent('叠穿 复古 罗纹 吊带');
 assert.deepEqual(i.features,['ribbed']);assert.deepEqual(i.styleFeatures,[]);assert.equal(i.category,'cami_top');
 for(const term of i.searches){assert.match(term,/ribbed|rib knit/);assert.match(term,/cami|camisole|tank top/);assert.doesNotMatch(term,/layer|retro|vintage/)}
 assert.throws(()=>parseSearchIntent('叠穿 学院 复古'),/请写明品类/);
});
test('catalog ranks relevant fabrics before the 80 item limit without inventing image evidence',async()=>{
 const brand={name:'Fashion',url:'https://fashion-example.com',enabled:true,groups:['女装']};
 const plain=Array.from({length:90},(_,i)=>({title:'Plain Cami Top '+i,url:brand.url+'/products/plain-'+i}));
 const match={title:'Ribbed Cami Top',url:brand.url+'/products/ribbed-cami'};
 const excluded={title:'Lace Ribbed Cami Top',url:brand.url+'/products/lace-ribbed-cami'};
 const result=await searchBrand(brand,'罗纹 吊带，不要蕾丝','女装',{catalogItems:async()=>[excluded,...plain,match]},[brand],()=>{throw Error('unexpected network request')});
 assert.equal(result.items.length,80);assert.equal(result.items[0].url,match.url);assert.ok(!result.items.some(p=>p.url===excluded.url));
 assert.ok(result.items.some(p=>p.title.startsWith('Plain')));
});
test('tasks retain 200 brand support after removing style keywords',async()=>{
 const bucket=memoryBucket();for(let i=0;i<201;i++)await bucket.put('brands/custom-'+i+'.json',JSON.stringify({id:'custom-'+i,name:'Custom '+i,url:'https://fashion-example.com/brand-'+i,enabled:true,groups:['女装']}));
 const ids=Array.from({length:200},(_,i)=>'custom-'+i),body={query:'罗纹吊带',group:'女装',season:'27SS',brandIds:[...ids,ids[0]]};
 const job=await createJob(bucket,body);assert.equal(MAX_BRANDS_PER_JOB,200);assert.equal(job.sources.length,200);assert.equal(new Set(job.brandIds).size,200);
 const saved=await (await bucket.get('records/'+job.id+'.json')).json();assert.equal(saved.sources.length,200);assert.deepEqual(saved.intent.styleFeatures,[]);
 await assert.rejects(createJob(bucket,{...body,brandIds:[...ids,'custom-200']}),/最多200/);
});

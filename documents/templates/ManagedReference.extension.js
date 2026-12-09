const resources = require('./resources.common.js');
const relationshipKeys = ['inheritance', 'implements', 'derivedClasses', 'inheritedMembers', 'extensionMethods'];

function prepareSignature(syntax, strings) {
    if (!syntax) return;
    const value = syntax.fieldValue || syntax.propertyValue || syntax.eventType || syntax.return;
    if (value) {
        const labelKey = 'ui.reference.' + (syntax.return ? 'returns' : 'value');
        syntax.apiValueReference = value.type?.specName?.[0]?.value;
        syntax.apiResult = {
            labelKey,
            label: resources.get(strings, labelKey),
            type: syntax.apiValueReference,
            description: value.description,
            showType: !syntax.content?.[0]?.value
        };
    }
    syntax.apiParameterDescriptions = (syntax.parameters || []).filter(parameter => parameter.description?.trim());
    syntax.apiTypeParameterDescriptions = (syntax.typeParameters || []).filter(parameter => parameter.description?.trim());
}

function uidSuffix(uid) {
    let hash = 2166136261;
    for (let index = 0; index < uid.length; index++) hash = Math.imul(hash ^ uid.charCodeAt(index), 16777619);
    return (hash >>> 0).toString(16);
}

exports.postTransform = function (model) {
    const strings = resources.prepare(model);
    model.apiName = model.name?.[0]?.value || model.uid;
    model.title = model.apiName;
    model.apiKind = (model.type || (model.isNamespace ? 'Namespace' : 'Type')).toLowerCase();
    model.apiNamespaceUid = !model.isNamespace ? model.namespace?.uid : null;
    model.apiAssembly = !model.isNamespace && model.assemblies?.[0] ? `${model.assemblies[0]}.dll` : null;
    model.apiSeeAlsoId = 'seealso';
    const hasRelationships = relationshipKeys.some(key => model[key]?.length > 0);
    model.apiHasTypeDetails = !model.isNamespace && (hasRelationships || !!model.namespace?.uid || !!model.assemblies?.length);
    model.apiTypeDetailsKey = 'ui.reference.' + (hasRelationships ? 'relationships' : 'metadata');
    model.apiTypeDetailsLabel = resources.get(strings, model.apiTypeDetailsKey);
    prepareSignature(model.syntax, strings);
    if (model.syntax) {
        model.syntax.apiBaseReferences = [...(model.inheritance || []), ...(model.implements || [])]
            .map(type => ({ type: type.specName?.[0]?.value })).filter(reference => reference.type);
    }

    const anchors = new Set([model.id]);
    const overloads = new Set();
    for (const group of model.children || []) {
        group.apiTitleKey = 'ui.reference.' + (model.isEnum ? 'values' : group.id === 'eii' ? 'implementations' : group.id);
        group.apiTitle = resources.get(strings, group.apiTitleKey);
        group.apiCount = (group.children || []).length;
        for (const item of group.children || []) {
            item.apiName = item.name?.[0]?.value || item.uid;
            // DocFX normalizes pointer/by-ref UIDs to identical IDs in some overloads.
            // Keep the first canonical anchor; later members get stable local anchors.
            let anchor = item.id;
            if (anchors.has(anchor)) anchor += '_' + uidSuffix(item.uid);
            item.apiAnchor = anchor;
            anchors.add(anchor);
            item.apiSeeAlsoId = anchor + '_seealso';
            if (item.overload && !overloads.has(item.overload.id)) {
                item.apiOverload = item.overload;
                overloads.add(item.overload.id);
            }
            prepareSignature(item.syntax, strings);
            item.apiCompact = !(item.summary?.trim() || item.conceptual?.trim() || item.remarks?.trim()
                || item.example?.length || item.exceptions?.length || item.seealso?.length
                || item.syntax?.apiParameterDescriptions?.length || item.syntax?.apiTypeParameterDescriptions?.length
                || (item.syntax?.apiResult && (item.syntax.apiResult.showType || item.syntax.apiResult.description?.trim())));
        }
    }
    if (model.namespace?.uid && model.namespace.specName) {
        for (const name of model.namespace.specName) {
            name.value = `<a class="xref" href="${model.namespace.uid}.html">${model.namespace.uid}</a>`;
        }
    }
    return model;
};
